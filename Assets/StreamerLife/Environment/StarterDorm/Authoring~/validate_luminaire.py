"""Independent geometry + bounded illumination screening for the *native observed* dorm issue.
The WARP 51647251001 screenshot showed hard square self-shadow/ceiling hotspot, not a missing shader.
This numerical fixture checks physical ranges and direct/return balance. It is not a Unity-rendered frame.
"""
from pathlib import Path
import numpy as np,math,struct,gzip,io
root=Path(__file__).resolve().parents[2]
r=root/'Resources/StarterDorm';f=io.BytesIO(gzip.decompress((r/'CeilingLight.bytes').read_bytes()));assert f.read(4)==b'APT1';n=struct.unpack('<i',f.read(4))[0];parts={}
for _ in range(n):
 name=f.read(f.read(1)[0]).decode();v,i=struct.unpack('<ii',f.read(8));verts=np.frombuffer(f.read(32*v),'<f4').reshape(-1,8)[:,:3];f.read(4*i);parts[name]=verts
assert set(parts)=={'Enamel','GlobeGlass'}
y=parts['GlobeGlass'][:,1].min();assert .032<y-2.385<.035
source=(root/'ApartmentLighting.cs').read_text()
for m in ('dorm?LightType.Spot:LightType.Point','166f','145f','2.385f','308f,192f','9.5f,6.3f','dorm?LightUnit.Nits:LightUnit.Candela,!dorm','3.25f,3.15f'):
 assert m in source,m
def key(p,n,cd,modern):
 p=np.asarray(p);n=np.asarray(n);s=np.array([0,2.385 if modern else 2.437,-.08]);r=s-p;length=np.linalg.norm(r);r/=length
 angle=math.degrees(math.acos(np.clip(r[1],-1,1))) # downward light, point-to-source points up
 fac=np.clip((83-angle)/(83-72.5),0,1) if modern else 1
 return cd*max(0,np.dot(n,r))*fac/length**2
def transfer(p,n,s,direction,u,v,emit):
 a=np.linspace(-.475,.475,20);xy=np.array([(x,y)for x in a for y in a]);t=np.asarray(s)+(xy[:,0,None]*u+xy[:,1,None]*v)-p
 ray=t/np.linalg.norm(t,axis=1)[:,None];return emit*np.linalg.norm(u)*np.linalg.norm(v)*np.mean(np.maximum(0,ray@n)*np.maximum(0,-ray@direction)/np.sum(t*t,axis=1))
for evening in (False,True):
 cd=192 if evening else 308;orig=180 if evening else 290;white=6.3 if evening else 9.5
 floor=np.array([(x,.015,z)for x in (-.95,-.40,.26,.72,1.17)for z in (-.86,-.24,.33,1.0)])
 desk=np.array([(x,.75,z)for x in (1.25,1.48,1.69)for z in (-.56,-.14,.28)])
 ceil=np.array([(x,2.488-.006,z)for x in (-1.65,-.86,0,.86,1.65)for z in (-1.53,-.70,-.08,.63,1.42)])
 def ret(p,n,light):
  return transfer(p,n,[0,.12,-.04],[0,1,0],np.array([3.25,0,0]),np.array([0,0,3.15]),light)
 a=np.array([key(p,[0,1,0],cd,True)for p in floor]);b=np.array([key(p,[0,1,0],cd,True)for p in desk])
 oldpeak=max(key(p,[0,-1,0],orig,False)for p in ceil);c=np.array([key(p,[0,-1,0],cd,True)+ret(p,np.array([0,-1,0]),white)for p in ceil])
 dark=np.array([ret(p,np.array([0,-1,0]),white*.1)for p in ceil])
 print('evening',evening,'clear direct floor/desk medians',round(np.median(a),1),round(np.median(b),1),'ceiling no-occlusion point peak',round(oldpeak,1),'-> bounded diffuse range',c.min().round(1),c.max().round(1))
 assert np.median(a)>20 and np.median(b)>26 and np.min(c)>3 and np.max(c)<oldpeak*.05 and np.max(c)/np.min(c)<3.4
 assert np.max(dark)<np.max(c)*.12
print('PASS: physical diffuser gap, downward shadowed emitter, bounded smooth reflected return, dark floor responds. Native screenshot required.')
