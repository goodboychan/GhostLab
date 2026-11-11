"""Fit display-only SO-101 joint zeros from cm ruler readings and score untouched poses.

Input is a JSON file with rows (id, use='fit'/'check', radians, physical [front,right,up] cm).
There is no serial, actuator or network code in this tool. Recenter and link lengths are never fitted.
"""
import argparse
import json
from pathlib import Path

import numpy as np

NAMES=('shoulder_pan','shoulder_lift','elbow_flex','wrist_flex','wrist_roll','gripper_frame_joint')
ROOT=Path(__file__).resolve().parents[3]
PROFILE=json.loads((ROOT/'Assets/GhostLab/Resources/SO101/robot-profile.json').read_text(encoding='utf-8-sig'))
JOINTS={j['name']:j for j in PROFILE['joints']}


def rot(axis,angle):
    axis=np.asarray(axis,dtype=float)
    x,y,z=axis/np.linalg.norm(axis)
    k=np.array([[0,-z,y],[z,0,-x],[-y,x,0]])
    return np.eye(3)+np.sin(angle)*k+(1-np.cos(angle))*(k@k)


def position(q,offsets):
    pos=np.zeros(3); basis=np.eye(3)
    for i,name in enumerate(NAMES):
        joint=JOINTS[name]
        # Output origin is the pan output pivot. URDF base axes stay fixed during rotation.
        if i: pos+=basis@joint['originXyz']
        r,p,y=joint['originRpy']
        basis=basis@rot((0,0,1),y)@rot((0,1,0),p)@rot((1,0,0),r)
        if i<len(q): basis=basis@rot(joint['axis'],q[i]+np.deg2rad(offsets[i]))
    return 100*pos*np.array([1,-1,1])


def fit(rows,prior):
    training=[r for r in rows if r['use']=='fit']
    held=[r for r in rows if r['use']=='check']
    if len(training)<4 or len(held)<2: raise ValueError('Need four distinct fit poses and two reserved checks')
    prior=np.asarray(prior,float)
    if len(prior)!=5 or not np.all(np.isfinite(prior)): raise ValueError('Invalid independent prior')
    def residual(x):
        offsets=np.r_[x,prior[4]]
        return np.concatenate([(position(r['radians'],offsets)-r['physical'])*r.get('weight',1.)**.5 for r in training])
    # Small, regularized joint-zero corrections to the independently measured Neubius profile.
    # The fixed-jaw reference is very close to the roll axis; its position cannot establish roll zero.
    x=prior[:4].copy()
    penalty=.14
    for _ in range(50):
        residuals=residual(x)
        jac=np.stack([(residual(x+step)-residual(x-step))/.02 for step in np.eye(4)*.01],axis=1)
        if np.linalg.matrix_rank(jac)<4: raise ValueError('Pose geometry cannot identify four zero offsets')
        delta=np.linalg.lstsq(np.vstack((jac,penalty*np.eye(4))),
                            -np.r_[residuals,penalty*(x-prior[:4])],rcond=None)[0]
        next_x=np.clip(x+delta,prior[:4]-30,prior[:4]+30)
        if np.max(np.abs(next_x-x))<1e-5: break
        x=next_x
    offsets=np.r_[x,prior[4]].round(5).tolist()
    scores=[]
    for r in rows:
        part={'id':r['id'],'use':r['use'],'physicalCm':r['physical'],'jointRadians':r['radians']}
        for tag,off in [('nominal',[0]*5),('prior',prior),('candidate',offsets)]:
            xyz=position(r['radians'],off)
            diff=xyz-r['physical']
            part[tag]={'xyzCm':xyz.round(3).tolist(),'errorXYZCm':diff.round(3).tolist(),'errorCm':round(float(np.linalg.norm(diff)),3)}
        scores.append(part)
    accepted=all(s['candidate']['errorCm']<s['nominal']['errorCm'] for s in scores if s['use']=='check')
    return {'axes':'forward, right, up; cm from pan output pivot to fixed inner jaw, 6 mm behind nose',
            'sourceUrdf':PROFILE['sourceUrdfSha256'],'priorDegrees':prior.tolist(),'candidateDegrees':offsets,
            'candidateImprovesBothReservedPoses':accepted, 'poses':scores}


if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('dataset',type=Path);p.add_argument('output',type=Path)
    args=p.parse_args()
    dataset=json.loads(args.dataset.read_text(encoding='utf-8-sig'))
    result=fit(dataset['rows'],dataset['priorDegrees'])
    args.output.write_text(json.dumps(result,indent=2)+'\n',encoding='utf-8')
