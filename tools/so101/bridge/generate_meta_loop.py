"""Author the offline Meta loop demo. The units here are URDF metres and radians."""
import json
import numpy as np
from fit_alignment import JOINTS, NAMES, PROFILE, ROOT, rot

# One continuous cubic centerline. Coordinates describe the upright front view.
CURVES=np.array([
    [[.12,.07],[-.065,.07],[.075,.94],[.275,.94]],
    [[.275,.94],[.465,.94],[.641,.07],[.827,.07]],
    [[.827,.07],[1.095,.07],[.905,.95],[.724,.95]],
    [[.724,.95],[.495,.95],[.314,.07],[.12,.07]]],dtype=float)
OFFSETS=np.deg2rad(PROFILE['displayJointOffsetsDegrees'])
JOINT_LIST=[JOINTS[n] for n in NAMES]
ORIGINS=[np.array(j['originXyz']) for j in JOINT_LIST]
BASES=[rot((0,0,1),j['originRpy'][2])@rot((0,1,0),j['originRpy'][1])@rot((1,0,0),j['originRpy'][0]) for j in JOINT_LIST]
AXES=[np.array(j['axis']) for j in JOINT_LIST[:5]]
LOW=np.array([j['limitLower'] for j in JOINT_LIST[:5]])+.012
HIGH=np.array([j['limitUpper'] for j in JOINT_LIST[:5]])-.012
PREFERRED=np.deg2rad([18,-73,82,4,-90])

def centerline(count=241):
    t=np.linspace(0,1,401)[:,None]
    curve=np.vstack([((1-t)**3*a+3*(1-t)**2*t*b+3*(1-t)*t*t*c+t**3*d)[:-1] for a,b,c,d in CURVES]+[CURVES[0,:1]])
    arc=np.r_[0,np.linalg.norm(np.diff(curve,axis=0),axis=1).cumsum()]
    u=np.linspace(0,1,count)
    # Ease into the first stroke and out of the last; arc length controls the rest.
    phase=u-np.sin(2*np.pi*u)/(2*np.pi)*.32
    xy=np.column_stack([np.interp(phase*arc[-1],arc,curve[:,k]) for k in range(2)])
    xy=(xy-curve.min(0))/(curve.max(0)-curve.min(0))-.5
    # Tilt the writing plane toward a seated observer. The focus is in front of the arm.
    return np.column_stack([.242+xy[:,0]*.203,-.143+xy[:,1]*.026,.172+xy[:,1]*.122])

def forward(q):
    p=np.zeros(3);basis=np.eye(3); pivots=[];axes=[]
    for i in range(len(JOINT_LIST)):
        if i:p+=basis@ORIGINS[i]
        basis=basis@BASES[i]
        if i<5:
            pivots.append(p.copy());axes.append(basis@AXES[i]);basis=basis@rot(AXES[i],q[i])
    return p,np.cross(axes,p-np.array(pivots)).T

def solve(target):
    # Start identically for every point so the joint trajectory closes as well as its tip.
    q=PREFERRED.copy()
    for _ in range(100):
        point,j=forward(q)
        error=target-point
        if np.linalg.norm(error)<.000008: return q
        jac=j[:,:4]
        inverse=jac.T@np.linalg.inv(jac@jac.T+np.eye(3)*.00002)
        step=inverse@error+(np.eye(4)-inverse@jac)@((PREFERRED[:4]-q[:4])*.25)
        q[:4]=np.clip(q[:4]+np.clip(step,-.18,.18),LOW[:4],HIGH[:4])
    return q

def generate():
    targets=centerline()
    q=np.array([solve(target) for target in targets])
    tip=np.array([forward(a)[0] for a in q])
    error=np.linalg.norm(tip-targets,axis=1)
    peak=np.max(abs(np.diff(q,axis=0)))*20
    print('tip residual (mm)',error.max()*1000,'peak speed (deg/s)',np.rad2deg(peak),
          'limits in degrees',np.round(np.rad2deg(q.min(0)),1),np.round(np.rad2deg(q.max(0)),1),flush=True)
    if error.max()>.0005 or peak>2.5 or np.max(abs(q[0]-q[-1]))>1e-5:
        raise ValueError('Unreachable, discontinuous or open demo path')
    sample=ROOT/'Assets/GhostLab/Resources/SO101/run.json'
    original=json.loads(sample.read_text(encoding='utf-8-sig'))
    data={key:original[key] for key in ('schemaVersion','robotProfileId','mappingId','modelHash','calibrationId','mappingVerified',
        'jointUnit','gripperUnit','interpolation','jointNames')}
    data.update(runId='demo-meta-loop-v1',title='Meta loop',sourceType='Synthetic',targetSemantic='Virtual drawing demonstration',
        clockDomain='demo.seconds',durationSeconds=12,maxInterpolationGapSeconds=.075)
    data['samples']=[{'timeSeconds':i/20,'measuredRadians':(a-OFFSETS).round(9).tolist(),
        'measuredGripperPercent':15,'valid':True,'measuredValid':True,'targetValid':False} for i,a in enumerate(q)]
    output=sample.with_name('meta-loop.json')
    output.write_text(json.dumps(data,separators=(',',':'))+'\n',encoding='utf-8')
    print(output,flush=True)

if __name__=='__main__':generate()
