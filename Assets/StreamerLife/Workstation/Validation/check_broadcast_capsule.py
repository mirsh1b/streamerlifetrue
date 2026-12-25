"""Offline source-geometry and cable-connector regression. Not a Windows Player screenshot."""
from pathlib import Path
import numpy as np,sys
w=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(w/'Authoring~'))
from preview_pose import Registration,data,apply
desk=Registration(w/'Resources/Workstation')
mesh,norm,tri=data(desk.src/'StudioMic.stmesh')
membership=np.repeat([r['joint'] for r in desk.plan['runs']],[r['count'] for r in desk.plan['runs']])
j=membership[tri];arm=np.all(j!=3,axis=1);head=np.all(j==3,axis=1)
assert np.all(arm|head),'a changed mesh crosses the mount boundary'
assert arm.sum()==11500 and head.sum()==5232,'refresh joint registration when the studio arm changes'
# The real cable moves with joint 3. Its copper centre is within its 3.1mm outer braid radius.
world=apply(desk.rest('StudioMic'),np.array([.24,.375-.063,-.515]))
for t in np.linspace(0,1,11):
    pose,_=desk.matrices(t)
    cable,_,_=desk.world('StudioLead',t)
    gap=np.linalg.norm(cable-apply(pose[3],world),axis=1).min()
    assert gap<.004,(t,'cable disconnected',gap)
print('11,500 registered arm triangles preserved; 5,232 old head/filter triangles replaced; real cable contact <4mm across 11 poses.')
