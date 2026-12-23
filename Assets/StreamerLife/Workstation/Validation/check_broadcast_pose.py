"""Offline mechanical acceptance: Blender BVH over the *shipped* quantized triangles in both microphone states.
blender -b -t 2 -noaudio -P Assets/StreamerLife/Workstation/Validation/check_broadcast_pose.py
This is collision/pose evidence, not a Unity player or a visual quality guarantee.
"""
from pathlib import Path
import sys,math,json,os
import numpy as np
from mathutils.bvhtree import BVHTree
root=Path(__file__).resolve().parents[1];sys.path.insert(0,str(root/'Authoring~'))
from preview_pose import Registration,apply
D=root/'Resources/Workstation';R=Registration(D)
def bvh(v,t):return BVHTree.FromPolygons(v.tolist(),t.tolist(),all_triangles=True,epsilon=0.)
def bound(v):return (v.min(axis=0),v.max(axis=0))
def possible(a,b):return np.all(a[0]<=b[1]) and np.all(a[1]>=b[0])
def examine(pad):
 R=Registration(D,pad);obstacles={}
 for name in ('Monitor','Keyboard','Mug','Mouse','Headphones','StationSketch'):
  v,n,tri=R.world(name,0.)
  if pad.startswith('mat_desk_') and name in ('Monitor','Keyboard','Headphones','StationSketch'):v=v+[0,.00305,0]
  if name=='Mouse':
   # The source mesh includes a thin mouse mat. Test hard equipment, not contact with soft desk lining.
   tri=tri[v[tri][:,:,1].max(axis=1)>.745]
  obstacles[name]=(bvh(v,tri),bound(v[tri].reshape(-1,3)))
 hits={};steps=61;hard=['StudioMic','OldMic','StudioLead','BudgetLead'];clamp=[];caps=[];usb=[];dist={};eye=np.array([0,1.12,-.75]);mx={}
 for j in range(steps):
  t=j/(steps-1)
  for name in hard:
   v,n,tri=R.world(name,t);assert np.isfinite(v).all() and np.isfinite(n).all()
   a=bound(v);tree=None
   for k,(ot,box) in obstacles.items():
    if not possible(a,box):continue
    if tree is None:tree=bvh(v,tri)
    count=len(tree.overlap(ot))
    if count:hits.setdefault((name,k),[]).append((j,count))
   if name=='OldMic':
    base=v[v[:,1]<v[:,1].min()+.023];assert -.351<base[:,2].min() and base[:,2].max()<.351 and abs(base[:,0]).max()<.701,'desktop support'
    shell=v[v[:,1]>v[:,1].max()-.065].mean(axis=0)
   elif name=='StudioMic':
    joints=R.guide['StudioMic'] if 'StudioMic' in R.guide else R.weights(name,v);b=joints[:,0].astype(bool)
    rest=R.rigs[name][0];clamp.append(np.max(np.linalg.norm(v[b]-rest[b],axis=1)))
    select=(rest[:,1]>1.15)&(np.abs(rest[:,2]+.295)<.015);shell=v[select].mean(axis=0)
   else:
    rv=R.rigs[name][0];p=(rv[:,1]<.312)&(np.abs(rv[:,0]-.491)<.02)
    usb.append(np.max(np.linalg.norm(v[p]-rv[p],axis=1)));continue
   if j==0:dist[name]=[np.linalg.norm(shell-eye),0.]
   if j==steps-1:dist[name][1]=np.linalg.norm(shell-eye)
  print('',end='')
 print(pad,'stationary clamp / PC plugs max displacement',max(clamp),max(usb))
 print(pad,'rest vs live distances (metres to seated mouth reference)',dist)
 for k,vs in hits.items():print('overlap',k,'phases',len(vs),'first/last',vs[0],vs[-1])
 assert max(clamp)<1e-6 and max(usb)<.00015
 assert all(live<rest-.18 for rest,live in dist.values())
 assert not hits,('microphone/cable intersects neighboring hard equipment',hits)
for pad in ("mat_starter","mat_small_ink","mat_desk_wave"):examine(pad)
styles=json.loads((D/'DeskFinishes.json').read_text())['styles'];assert len(styles)==6 and len(set(tuple(s['linearMultiplier']) for s in styles))==6
assert all(0<=s['smoothMin']<s['smoothMax']<=1 for s in styles)
assert styles[0]['linearMultiplier']==[1,1,1] and styles[-1]['smoothMax']<styles[0]['smoothMax'] 
# Check the actual finish color target, not an arbitrary max multiplier: blue is naturally weaker in the warm source wood.
linear=lambda c: c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4
base=np.array([linear(c/255) for c in (172,148,125)])
for s in styles:
 target=np.array([linear(int(s['srgb'][n:n+2],16)/255)for n in (1,3,5)])
 assert np.max(np.abs(base*np.array(s['linearMultiplier'])-target))<.00001
assert max(base*np.array(styles[-1]['linearMultiplier']))<.05
print('61 actual triangle poses per variant and mat size: stationary mounts, neighboring equipment, rigid desk support and all six optical finishes validated.')
