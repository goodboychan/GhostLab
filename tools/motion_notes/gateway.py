"""Paired Quest motion notes. Only validated joint observations leave GX10."""
import hashlib
from contextlib import closing
import json
import math
import os
import re
import shlex
import sqlite3
import ssl
import threading
import urllib.error
import urllib.request
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

CONFIG=Path.home()/'.config/ghostlab'
STATE=Path.home()/'.local/state/ghostlab-motion-notes'
MODEL=os.environ.get('GHOSTLAB_META_MODEL','muse-ember-1.0')
POLICY='motion-notes-en-v4'
JOINTS={'base','shoulder','elbow','wrist','roll','gripper'}
KINDS={'turn_low','turn_high','peak','trough','rise','fall','hold','sample'}
INFERENCE_LOCK=threading.Lock()

class Unavailable(Exception):
    def __init__(self,code,status=503):self.code=code;self.status=status

def key():
    variable=os.environ.get('GHOSTLAB_KEY_NAME','MODEL_API_KEY')
    if os.environ.get(variable):return os.environ[variable]
    path=Path(os.environ.get('GHOSTLAB_KEY_FILE',CONFIG/'model-api.key')).expanduser()
    try:
        value=path.read_text(encoding='utf-8-sig').strip()
        if os.environ.get('GHOSTLAB_KEY_NAME'):
            for line in value.splitlines():
                match=re.fullmatch(r'\s*(?:export\s+)?'+re.escape(variable)+r'\s*=\s*(.+)',line)
                if match:
                    words=shlex.split(match[1],comments=True)
                    if len(words)==1:return words[0]
            raise Unavailable('key_unavailable')
        if value and not any(c.isspace() for c in value):return value
    except (OSError,ValueError):pass
    raise Unavailable('key_unavailable')

def check_request(req):
    if not isinstance(req,dict) or set(req)-{'version','source','facts','mappingVerified'} or not {'version','source','facts'}<=set(req) or req['version']!=1 or req['source'] not in ('Recorded','Synthetic'):
        raise ValueError('invalid request')
    req.setdefault('mappingVerified',False)
    if type(req['mappingVerified']) is not bool:raise ValueError('invalid mapping status')
    facts=req['facts']
    if not isinstance(facts,list) or not 1<=len(facts)<=4:raise ValueError('fact count')
    for i,f in enumerate(facts):
        if not isinstance(f,dict) or set(f)!={'id','joint','kind','time','from','value','to'} or f['id']!='e'+str(i) or f['joint'] not in JOINTS or f['kind'] not in KINDS:raise ValueError('invalid event')
        for n in ('time','from','value','to'):
            x=f[n]
            if type(x) not in (float,int) or not math.isfinite(x) or abs(x)>(1e8 if n=='time' else 1e4) or (n=='time' and x<0):raise ValueError('invalid observation')
    return req

def wordings(f):
    joint={'base':'Base rotation','shoulder':'Shoulder','elbow':'Elbow','wrist':'Wrist bend',
           'roll':'Wrist roll','gripper':'Gripper'}[f['joint']]
    unit=' percent open' if f['joint']=='gripper' else ' degrees'
    value=f"{f['value']:.1f}".removesuffix('.0')+unit
    kind=f['kind']
    if kind in ('turn_high','turn_low'):
        verbs=('reverses direction at','changes direction at')
    elif kind=='peak':
        verbs=(('opening' if f['joint']=='gripper' else 'angle')+' peaks at',)
    elif kind=='trough':verbs=('reaches a local minimum of',)
    elif kind=='rise':verbs=('increases to','rises to')
    elif kind=='fall':verbs=('decreases to','falls to')
    elif kind=='hold':
        where=' at' if f['from']==f['to'] else ' near'
        verbs=('stays'+where,'remains'+where)
    else:verbs=('reads',)
    return [f'{joint} {verb} {value}.' for verb in verbs]

def checked_lines(lines,facts):
    if not isinstance(lines,list) or not 1<=len(lines)<=2:raise Unavailable('invalid_model_notes',502)
    observed={f['id']:f for f in facts};selected=set()
    for line in lines:
        if not isinstance(line,dict) or set(line)!={'eventId','sentence'}:raise Unavailable('invalid_model_notes',502)
        ident=line['eventId'];sentence=line['sentence']
        if not isinstance(ident,str) or ident not in observed or ident in selected or not isinstance(sentence,str):
            raise Unavailable('invalid_model_notes',502)
        selected.add(ident)
        if sentence not in wordings(observed[ident]):raise Unavailable('unsupported_event',502)
    return sorted(lines,key=lambda row:observed[row['eventId']]['time'])

def infer(req,correction=None,admit=None):
    events=[dict(f,wordings=wordings(f)) for f in req['facts']]
    sentences=list(dict.fromkeys(s for e in events for s in e['wordings']))
    item={'type':'object','properties':{'eventId':{'type':'string','enum':[f['id'] for f in events]},
          'sentence':{'type':'string','enum':sentences}},'required':['eventId','sentence'],'additionalProperties':False}
    schema={'type':'object','properties':{'lines':{'type':'array','items':item}},'required':['lines'],'additionalProperties':False}
    instructions=('Choose one or two distinct salient events to explain this selected robot motion. '
        'Prefer a clear reversal or sustained gripper opening; choose well separated moments if informative. '
        'For each event return its ID and one of its own supplied English wordings verbatim. '
        'Only turn_high and turn_low are confirmed reversals. Peak and trough are local extrema. '
        'Times refer to the original clip. Synthetic sources describe a simulation.')
    if correction:instructions+=' Match each sentence exactly to its own event ID.'
    observations={'source':req['source'],'mappingVerified':req['mappingVerified'],'events':events}
    body={'model':MODEL,'reasoning_effort':'minimal','max_completion_tokens':384,
          'messages':[{'role':'system','content':instructions},{'role':'user','content':json.dumps(observations,separators=(',',':'))}],
          'response_format':{'type':'json_schema','json_schema':{'name':'motion_notes','strict':True,'schema':schema}}}
    upstream=urllib.request.Request('https://api.meta.ai/v1/chat/completions',data=json.dumps(body).encode(),
        headers={'Authorization':'Bearer '+key(),'Content-Type':'application/json','User-Agent':'GhostLab-Motion-Notes/0.6.1'})
    try:
        if admit:admit()
        with urllib.request.urlopen(upstream,timeout=22) as response:
            data=json.loads(response.read(65537));choice=data['choices'][0]
        if choice.get('finish_reason')!='stop':raise Unavailable('incomplete_model_notes',502)
        lines=checked_lines(json.loads(choice['message']['content'])['lines'],req['facts'])
        usage=data.get('usage',{})
        print('Meta generation complete',MODEL,'input',usage.get('prompt_tokens'),'output',usage.get('completion_tokens'),flush=True)
        return {'version':1,'model':MODEL,'lines':lines}
    except Unavailable as e:
        if not correction and e.code in ('wrong_joint','unsupported_model_claim','unsupported_model_number','unsupported_event','invalid_model_notes'):
            print('Retrying rejected model wording',e.code,flush=True)
            return infer(req,e.code,admit)
        raise
    except urllib.error.HTTPError as e:
        print('Meta HTTP',e.code,flush=True)
        raise Unavailable('provider_'+str(e.code),429 if e.code==429 else 502) from None
    except (OSError,ValueError,KeyError,IndexError,TypeError):
        raise Unavailable('provider_unavailable',502) from None

def response_for(req,db,generate=infer):
    req=check_request(req)
    content=json.dumps([POLICY,MODEL,req],sort_keys=True,separators=(',',':'),allow_nan=False).encode()
    identity=hashlib.sha256(content).hexdigest()
    # Recheck the durable cache inside the lock so concurrent saves cannot spend twice.
    with INFERENCE_LOCK,closing(sqlite3.connect(db)) as con,con:
        con.execute('create table if not exists notes (digest text primary key, response text not null)')
        hit=con.execute('select response from notes where digest=?',(identity,)).fetchone()
        if hit:return json.loads(hit[0]),True
        result=generate(req)
        con.execute('insert into notes values (?,?)',(identity,json.dumps(result)))
        return result,False

class Handler(BaseHTTPRequestHandler):
    def log_message(self,*args):pass
    def setup(self):
        super().setup();self.connection.settimeout(26)
    def send_json(self,status,value):
        data=json.dumps(value,separators=(',',':')).encode()
        self.send_response(status);self.send_header('Content-Type','application/json');self.send_header('Content-Length',str(len(data)))
        self.end_headers();self.wfile.write(data)
    def do_POST(self):
        if self.path!='/v1/motion-notes':return self.send_json(404,{'error':'not_found'})
        token=self.headers.get('Authorization','')
        if not token.startswith('Bearer ') or len(token)>160:return self.send_json(401,{'error':'pair_device'})
        digest=hashlib.sha256(token[7:].encode()).hexdigest()
        if not (CONFIG/'motion-clients'/digest).is_file():return self.send_json(401,{'error':'pair_device'})
        try:
            length=int(self.headers.get('Content-Length','0'))
            if not 0<length<=8192:return self.send_json(413,{'error':'invalid_length'})
            result,hit=response_for(json.loads(self.rfile.read(length)),STATE/'cache.sqlite3')
            print('Motion notes', 'cache hit' if hit else 'generated',len(result['lines']),flush=True)
            self.send_json(200,result)
        except (ValueError,TypeError):self.send_json(400,{'error':'invalid_evidence'})
        except Unavailable as e:self.send_json(e.status,{'error':e.code})
        except (BrokenPipeError,ConnectionResetError):pass
        except (OSError,sqlite3.Error):self.send_json(503,{'error':'service_unavailable'})

def main():
    os.umask(0o077);STATE.mkdir(parents=True,exist_ok=True)
    server=ThreadingHTTPServer((os.environ['GHOSTLAB_BIND'],int(os.environ.get('GHOSTLAB_PORT',48712))),Handler)
    tls=ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER);tls.minimum_version=ssl.TLSVersion.TLSv1_2
    tls.load_cert_chain(CONFIG/'motion-gateway.crt',CONFIG/'motion-gateway.key')
    server.socket=tls.wrap_socket(server.socket,server_side=True)
    print('GhostLab motion notes ready',MODEL,flush=True);server.serve_forever()
if __name__=='__main__':main()
