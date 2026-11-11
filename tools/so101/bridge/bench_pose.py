"""Read a stable pose via the existing OBS1 service; never opens the motor bus."""
import argparse
import datetime as dt
import json
import math
from pathlib import Path
import socket
import statistics
import time
import uuid


def hold(host, port=48710, count=16):
    observer=uuid.uuid4().hex
    samples=[]
    deadline=time.monotonic()+12
    with socket.socket(socket.AF_INET,socket.SOCK_DGRAM) as sock:
        sock.connect((host,port))
        sock.settimeout(.45)
        poll=0
        while len(samples)<count and time.monotonic()<deadline:
            poll+=1
            sock.send(f'OBS1 {observer} {poll}'.encode('ascii'))
            try:
                frame=json.loads(sock.recv(8192))
            except TimeoutError:
                continue
            if (frame.get('observerId')==observer and frame.get('poll')==poll and frame.get('valid') is True
                and frame.get('robotId')=='5AA9017076' and frame.get('kind') in ('measured','measured_outside_range')
                and frame.get('jointSchema')=='so101.arm5.rad.gripperPercent.v1'
                and len(frame.get('qMeasRad',[]))==5 and all(math.isfinite(v) for v in frame['qMeasRad'])):
                if samples and (frame['sessionId']!=samples[0]['sessionId'] or frame['clockDomain']!=samples[0]['clockDomain']):
                    samples.clear()
                if not samples or frame['sequence']>samples[-1]['sequence']:
                    samples.append(frame)
            time.sleep(.1)
    if len(samples)<count:
        raise RuntimeError('Could not read a complete stable hold')
    dims=list(zip(*(s['qMeasRad'] for s in samples)))
    spread=[math.degrees(max(v)-min(v)) for v in dims]
    if max(spread)>1.0:
        raise RuntimeError(f'Arm moved during hold: {spread}')
    return {'recordedUtc':dt.datetime.now(dt.timezone.utc).isoformat(),
            'jointRadians':[statistics.median(v) for v in dims], 'spreadDegrees':spread,
            'samples':samples}


if __name__=='__main__':
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument('output',type=Path)
    cli.add_argument('--host',default='192.168.50.27')
    args=cli.parse_args()
    result=hold(args.host)
    path=args.output
    path.parent.mkdir(parents=True,exist_ok=True)
    with path.open('x',encoding='utf-8') as f:
        json.dump(result,f,indent=2)
    print(path, [round(math.degrees(q),2) for q in result['jointRadians']],
          result['samples'][-1].get('gripperPercent'), max(result['spreadDegrees']))
