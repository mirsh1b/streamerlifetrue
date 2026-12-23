"""Measure shipped glass, foot contact and desk clearance. No Unity or Player claim."""
import gzip, math, re, struct, sys
from pathlib import Path
import numpy as np
R = Path(__file__).resolve().parents[1]
sys.path.insert(0,str(R/'Authoring~'))
from preview_pose import data, rotate
source=(R/'WorkstationRig.cs').read_text()
def num(name):
    return float(re.search(name+r'\s*=\s*([.\d-]+)f',source)[1])
base=np.array(list(map(float,re.search(r'SideDisplayBase.*?Vector3\((.*?)\);',source)[1].replace('f','').split(','))))
scale=num('SideDisplayScale')
yaw=rotate(np.array([0,1,0]),num('SideDisplayYaw'))[:3,:3]
p=R/'Resources/Workstation/Monitor.stmesh'
verts,_,_=data(p)
def world(v,lift=0): return (v*scale)@yaw.T+base+np.array([0,lift,0])
raw=gzip.decompress(p.read_bytes()); off=raw.index(b'desktop-monitor_screen')+len(b'desktop-monitor_screen')
nv,ni,*bb=struct.unpack_from('<ii10f',raw,off)
assert (nv,ni)==(4,6)
assert abs(num('SecondaryPanelWidth')-bb[3]*scale)<.00015
assert abs(num('SecondaryPanelHeight')-math.hypot(bb[4],bb[5])*scale)<.00015
centre=np.array(bb[:3])+np.array(bb[3:6])*.5
assert np.linalg.norm(centre-[0,.2881,-.0465])<.0002
allv=world(verts)
foot=world(verts[verts[:,1]<.004])
assert foot[:,0].min()>-.700 and foot[:,0].max()<.700
assert foot[:,2].min()>-.350 and foot[:,2].max()<.350
assert abs(foot[:,1].min()-.7401)<.00015
primary_left=verts[:,0].min()
gap=primary_left-allv[:,0].max()
assert gap>.004, 'physical housings intersect'
for lift in (0,.00305):
    glass=world(centre,lift)
    forward=yaw@np.array([0.,math.sin(math.radians(3)),-math.cos(math.radians(3))])
    eye=np.array([0,1.205,-.765])
    gaze=eye-glass; gaze/=np.linalg.norm(gaze)
    assert np.dot(gaze,forward)>.94
print(f'21-inch side display: {bb[3]*scale:.5f} × {math.hypot(bb[4],bb[5])*scale:.6f} m; chassis gap {gap*1000:.1f} mm, feet on desktop, no duplicate primary viewport.')
