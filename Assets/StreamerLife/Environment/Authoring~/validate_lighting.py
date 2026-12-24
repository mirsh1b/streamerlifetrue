"""Independent physical illuminance estimate from real packed room triangles and authored lights.
Not the HDRP light evaluator, camera tonemapper, GPU readback, or final visual acceptance.
Checks intentional redistribution of real light, missing-shadow fix, and dark palette response.
"""
from pathlib import Path
import gzip,struct,json,math,re,sys
import numpy as np
root=Path(sys.argv[1]);art=root/'Resources/ApartmentArt';source=(root/'ApartmentLighting.cs').read_text()
all_tri=[];no_opal=[]
for z in ('Shell','Kitchen','CeilingLight','Entry','Living','Sofa','Cabinet','Window','Cooking','ShelfPlant','Blackout'):
 b=gzip.decompress((art/(z+'.bytes')).read_bytes());n,=struct.unpack_from('<I',b,4);o=8
 for _ in range(n):
  l=b[o];o+=1;k=b[o:o+l].decode();o+=l;nv,ni=struct.unpack_from('<ii',b,o);o+=8
  v=np.frombuffer(b,dtype='<f4',count=nv*8,offset=o).reshape(-1,8)[:,:3].astype(float);o+=nv*32
  ix=np.frombuffer(b,dtype='<u4',count=ni,offset=o).reshape(-1,3);o+=4*ni;tri=v[ix];all_tri.append(tri)
  if not (k=='GlobeGlass' and z in ('Kitchen','CeilingLight')):no_opal.append(tri)
all_tri=np.concatenate(all_tri);no_opal=np.concatenate(no_opal)
class MeshRays:
 def __init__(self,t):self.orig=t[:,0];self.edges1=t[:,1]-t[:,0];self.edges2=t[:,2]-t[:,0]
 def clear(self,point,source):
  d=np.asarray(source)-point;distance=np.linalg.norm(d);d/=distance;p=np.cross(d,self.edges2);det=np.einsum('ij,ij->i',self.edges1,p)
  valid=np.abs(det)>1e-10;inv=np.zeros_like(det);inv[valid]=1/det[valid];tv=point-self.orig
  u=np.einsum('ij,ij->i',tv,p)*inv;q=np.cross(tv,self.edges1);v=(q@d)*inv;t=np.einsum('ij,ij->i',self.edges2,q)*inv
  return not np.any(valid & (u>=-1e-6)&(v>=-1e-6)&(u+v<=1.000001)&(t>.008)&(t<distance-.008))
legacy=MeshRays(all_tri);modern=MeshRays(no_opal)
def point_e(p,n,s,cd,dist,rays):
 d=np.asarray(s)-p;r=np.linalg.norm(d)
 if r>dist or not rays.clear(p,s):return 0.
 return cd*max(0.,np.dot(n,d/r))/r**2

def area_e(p,n,s,axis,u,v,area,lum,dist):
 # 12x12 midpoint quadrature of an ideal Lambertian diffuse rectangle, no shadowing.
 # Deliberately only for *represented reflected light*, not a claim about exact HDRP integration.
 total=0.;p=np.asarray(p);s=np.asarray(s);u=np.asarray(u);v=np.asarray(v)
 for i in range(12):
  for j in range(12):
   x=s+u*((i+.5)/12-.5)+v*((j+.5)/12-.5);d=x-p;r=np.linalg.norm(d)
   if r<.06 or r>dist:continue
   d/=r;total+=max(0.,np.dot(n,d))*max(0.,np.dot(axis,-d))/r**2
 return lum*area*total/144

def lux(pos,n,phase,rebalanced,wall=1.,ceiling=1.):
 p=np.array(pos);n=np.array(n);s1=(-.58,2.292,.61) if rebalanced else (-.58,2.184,.61);s2=(.89,2.239,-1.272) if rebalanced else (.89,2.122,-1.272)
 rays=modern if rebalanced else legacy
 cd1=(290 if phase==0 else 180) if rebalanced else (118 if phase==0 else 47)
 cd2=(175 if phase==0 else 110) if rebalanced else (95 if phase==0 else 42)
 e=point_e(p,n,s1,cd1,5.8,rays)+point_e(p,n,s2,cd2,4.9,rays)
 e+=area_e(p,n,(.527,1.473,-2.496),(0,-1,0),(1.18,0,0),(0,0,.031),1.18*.031,(1650 if phase==0 else 1090) if rebalanced else (1320 if phase==0 else 760),2.)
 e+=area_e(p,n,(-2.31,1.61,-.38),(1,0,0),(0,0,1.55),(0,1.64,0),1.55*1.64,wall*((21 if phase==0 else 14) if rebalanced else (9.3 if phase==0 else 3.5)),4.6)
 if rebalanced:e+=area_e(p,n,(-.08,2.61,.06),(0,-1,0),(3.9,0,0),(0,0,4.22),3.9*4.22,ceiling*(18 if phase==0 else 12),5.1)
 return e

# Actual visible standing route, desk top (workstation separate, no assertion about its shadow),
# free sections of north wall and cloth. Each p is physically scaled in metres.
sets={
 'floor':[(-1.1,.015,-2.05),(-.72,.015,-1.49),(-.46,.015,-.6),(-.22,.015,.03),(0,.015,.65),(1.43,.015,-.7),(1.55,.015,.3),(1.75,.015,1.05)],
 'desk':[(x,.748,z) for x in (.12,.65,1.1) for z in (1.55,1.75,1.95)],
 'northwall':[(x,y,2.785) for x in (-.72,.3,1.36) for y in (.9,1.55,2.22)],
 'blackout':[(2.105,y,z) for z in (.72,1.45,2.18) for y in (.85,1.45,2.12)]}
normals={'floor':(0,1,0),'desk':(0,1,0),'northwall':(0,0,-1),'blackout':(-1,0,0)}
for k,points in sets.items():
 for phase in (0,1):
  old=np.array([lux(p,normals[k],phase,False) for p in points]);new=np.array([lux(p,normals[k],phase,True) for p in points]);
  print(k,('day','evening')[phase], 'median lux estimate',round(np.median(old),1),'->',round(np.median(new),1),'range',np.round([new.min(),new.max()],1))
  assert np.median(new)>1.65*np.median(old) and new.min()>5,(k,phase,old,new)
  if k=='desk':assert np.median(new)>65 if phase==0 else np.median(new)>40
# Dark painted ceiling and wall have weaker return but not zero direct light in the route.
p=(0,.015,.65);n=(0,1,0);white=lux(p,n,1,True,1.,1.);black=lux(p,n,1,True,.08,.105)
assert 5<black<white;print('Dark surfaces return lux estimate',round(black,1),'vs neutral',round(white,1))
# Bind the paper-model assumptions to the actual authored source, rather than silently testing alternatives.
for pattern in ('290f,180f','175f,110f','21f,14f','18f,12f','3.8f,3.1f','2.292f','2.239f','ShadowCastingMode.Off'):
 assert pattern in source, pattern
assert 'LightType.Directional' not in source and source.count('LightType.Spot')==1 and 'dorm?LightType.Spot:LightType.Point' in source
print('PASS: physically plausible direct/bounded diffuse room return, neutral/dark reflection scaling, measured opal diffuser shadow removal. Native capture required.')
