"""Optional hosted evaluator gateway. Public input is only a range in the shipped recording."""
import bisect
from contextlib import closing
from datetime import datetime,timezone
import json
import math
import os
from http.server import BaseHTTPRequestHandler,ThreadingHTTPServer
from pathlib import Path
import sqlite3
import threading
from gateway import Unavailable, infer, response_for

JOINTS=('base','shoulder','elbow','wrist','roll','gripper')
def valid(s):return s.get('valid',True) and s.get('measuredValid',True) and s.get('measuredRadians') is not None
def tenth(v):return round(v*10)/10

class ReferenceRun:
    def __init__(self,run):
        self.id=run['runId'];self.duration=run['durationSeconds'];self.gap=run['maxInterpolationGapSeconds']
        self.samples=run['samples'];self.times=[s['timeSeconds'] for s in self.samples]
        self.verified=run['mappingVerified']
    def split(self,i):
        return i==0 or self.samples[i].get('breakBefore',False) or not valid(self.samples[i-1]) or self.times[i]-self.times[i-1]>self.gap
    def values(self,t):
        i=bisect.bisect_left(self.times,t);right=self.samples[i]
        if not valid(right):return [None]*6
        q=right['measuredRadians'];grip=right.get('measuredGripperPercent')
        if self.times[i]!=t:
            if self.split(i):return [None]*6
            left=self.samples[i-1];fraction=(t-self.times[i-1])/(self.times[i]-self.times[i-1])
            q=[a+(b-a)*fraction for a,b in zip(left['measuredRadians'],q)]
            g=left.get('measuredGripperPercent');grip=None if g is None or grip is None else g+(grip-g)*fraction
        return [v*180/math.pi for v in q]+[grip]
    def facts(self,start,end):
        ranks=[];spans=[[] for _ in JOINTS]
        def flush(j):
            seq=spans[j]
            if not seq:return
            t,v=zip(*seq);lo=v.index(min(v));hi=v.index(max(v));delta=v[hi]-v[lo];elapsed=t[-1]-t[0]
            def add(kind,i,a,b,score):
                ranks.append((score,dict(joint=JOINTS[j],kind=kind,time=t[i],**{'from':tenth(a),'value':tenth(v[i]),'to':tenth(b)})))
            for i in (lo,hi):
                if 0<i<len(v)-1:
                    op=max if i==lo else min;a=op(v[:i+1]);b=op(v[i:]);n=min(abs(a-v[i]),abs(b-v[i]))
                    if n>=8:add('turn_low' if i==lo else 'turn_high',i,a,b,150+min(n,90))
                    elif n>=2:add('trough' if i==lo else 'peak',i,a,b,132+n*.5)
            if delta>=3:
                i=max(lo,hi);add('rise' if lo<hi else 'fall',i,v[min(lo,hi)],v[i],45+min(delta,85))
            elif elapsed>=.45 and delta<=1.5:add('hold',len(v)-1,v[lo],v[hi],(138 if j==5 else 22)+min(elapsed,7))
            else:add('sample',0,v[0],v[0],2 if j==2 else 1)
            seq.clear()
        def take(t):
            for j,v in enumerate(self.values(t)):
                if v is None:flush(j)
                else:spans[j].append((t,v))
        take(start)
        for i in range(bisect.bisect_right(self.times,start),bisect.bisect_right(self.times,end)):
            if self.split(i):
                for j in range(6):flush(j)
            take(self.times[i])
        if self.times[bisect.bisect_left(self.times,end)]!=end:take(end)
        for j in range(6):flush(j)
        ranks.sort(key=lambda row:(-row[0],row[1]['time'],row[1]['joint'],row[1]['kind']))
        facts=[];used=set()
        for _,f in ranks:
            if f['joint'] in used:continue
            f['id']='e'+str(len(facts));facts.append(f);used.add(f['joint'])
            if len(facts)==4:break
        return facts
    def request(self,req):
        if not isinstance(req,dict) or set(req)!={'version','runId','start','end'} or req['version']!=1 or req['runId']!=self.id:raise ValueError('unsupported sample')
        lo,hi=req['start'],req['end']
        if any(type(v) not in (int,float) or not math.isfinite(v) for v in (lo,hi)) or not 0<=lo<hi<=self.duration:raise ValueError('invalid interval')
        facts=self.facts(lo,hi)
        if not facts:raise ValueError('no observations')
        return {'version':1,'source':'Recorded','mappingVerified':self.verified,'facts':facts}

class Budget:
    def __init__(self,path,total,daily):
        if total<=0 or daily<=0:raise ValueError('set positive provider call limits')
        self.path=path;self.total=total;self.daily=daily
    def reserve(self):
        day=datetime.now(timezone.utc).date().isoformat()
        with closing(sqlite3.connect(self.path)) as db,db:
            db.execute('create table if not exists usage(day text primary key, calls integer not null)')
            db.execute('begin immediate')
            total,today=db.execute('select coalesce(sum(calls),0),coalesce(sum(case when day=? then calls else 0 end),0) from usage',(day,)).fetchone()
            if total>=self.total or today>=self.daily:raise Unavailable('evaluation_quota',429)
            db.execute('insert into usage values (?,1) on conflict(day) do update set calls=calls+1',(day,))

class JudgeHandler(BaseHTTPRequestHandler):
    def log_message(self,*args):pass
    def setup(self):
        super().setup();self.connection.settimeout(35)
    def reply(self,status,data):
        body=json.dumps(data,separators=(',',':')).encode()
        self.send_response(status);self.send_header('Content-Type','application/json');self.send_header('Content-Length',str(len(body)));self.end_headers();self.wfile.write(body)
    def do_GET(self):
        self.reply(200,{'ready':True}) if self.path=='/healthz' else self.reply(404,{'error':'not_found'})
    def do_POST(self):
        if self.path!='/v1/judge-notes':return self.reply(404,{'error':'not_found'})
        if not self.server.slots.acquire(blocking=False):return self.reply(429,{'error':'busy'})
        try:
            size=int(self.headers.get('Content-Length',0))
            if not 0<size<=512:return self.reply(413,{'error':'invalid_length'})
            req=self.server.reference.request(json.loads(self.rfile.read(size)))
            result,_=response_for(req,self.server.cache,lambda r:infer(r,admit=self.server.budget.reserve))
            self.reply(200,dict(result,facts=req['facts']))
        except (ValueError,TypeError):self.reply(400,{'error':'invalid_selection'})
        except Unavailable as e:self.reply(e.status,{'error':e.code})
        except (BrokenPipeError,ConnectionResetError):pass
        except (sqlite3.Error,OSError):self.reply(503,{'error':'service_unavailable'})
        finally:self.server.slots.release()

def main():
    data=Path(os.environ.get('GHOSTLAB_STATE','/data'));data.mkdir(exist_ok=True,parents=True)
    reference=ReferenceRun(json.loads(Path(os.environ.get('GHOSTLAB_RUN','/app/run.json')).read_text(encoding='utf-8-sig')))
    server=ThreadingHTTPServer((os.environ.get('GHOSTLAB_BIND','127.0.0.1'),int(os.environ.get('PORT','8080'))),JudgeHandler)
    server.reference=reference;server.cache=data/'notes.sqlite3';server.slots=threading.BoundedSemaphore(6)
    server.budget=Budget(data/'usage.sqlite3',int(os.environ['GHOSTLAB_TOTAL_CALLS']),int(os.environ['GHOSTLAB_DAILY_CALLS']))
    server.serve_forever()
if __name__=='__main__':main()
