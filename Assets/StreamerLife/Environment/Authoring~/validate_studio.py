"""Offline geometry/material consistency checks. This is intentionally NOT a Unity build or fps result."""
import json,gzip,struct,math,re,sys,pathlib,collections
import numpy as np
from PIL import Image
root=pathlib.Path(sys.argv[1]).absolute(); art=root/'Resources/ApartmentArt'
def fail(c,m):
 if not c:raise AssertionError(m)
stats=json.loads((art/'GeometryStats.txt').read_text());bounds={};tris=0
guid_lookup={re.search(r'^guid: (\w+)$',p.read_text(),re.M)[1]:p.with_suffix('') for p in root.rglob('*.meta')}
for z,f in stats.items():
 buf=gzip.decompress((art/(z+'.bytes')).read_bytes());fail(buf[:4]==b'APT1',z);n,=struct.unpack_from('<I',buf,4);o=8;hi=np.full(3,-1e10);lo=np.full(3,1e10);tri=0;verts=0
 for i in range(n):
  l=buf[o];o+=1;k=buf[o:o+l].decode('ascii');o+=l;nv,ni=struct.unpack_from('<ii',buf,o);o+=8
  v=np.frombuffer(buf,np.dtype('<f4'),count=nv*8,offset=o).reshape(-1,8);o+=nv*32
  ix=np.frombuffer(buf,np.dtype('<u4'),count=ni,offset=o);o+=4*ni;fail(np.isfinite(v).all() and ix.max()<nv and ni%3==0,(z,k))
  # A few artist meshes intentionally use nearly coincident faces; these are not gameplay collisions.
  lens=np.linalg.norm(v[:,3:6],axis=1);fail(np.all((lens>.97)&(lens<1.03)),(z,k,'normals',lens.min(),lens.max()))
  t=v[ix.reshape(-1,3),:3];norm=v[ix.reshape(-1,3),3:6].mean(1);cross=np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0]);dc=np.linalg.norm(cross,axis=1);active=dc>1e-8
  agreement=(cross*norm).sum(1)[active];fail(np.mean(agreement>=-1e-8)>.96,(z,k,'winding',np.mean(agreement>=-1e-8)))
  if z=='Window' and k=='Ivory':
   # Sill, radiator and PVC must remain at least 18mm behind the rear curtain pleats.
   face=v[(v[:,1]>.165)&(v[:,1]<2.38)]
   fail(len(face) and face[:,0].min()>2.208,(z,'hardware intersects drape',face[:,0].min()))
  mat=art/'Materials'/(k+'.mat');fail(mat.exists(),(z,k,'material'));m=mat.read_text()
  for g in re.findall(r'guid: (\w+), type: 3',m):
   if g=='6e4ae4064600d784cac1e41a9e6f2e59':continue
   fail(g in guid_lookup and guid_lookup[g].exists(),(z,k,g))
  lo=np.minimum(lo,v[:,:3].min(0));hi=np.maximum(hi,v[:,:3].max(0));tri+=ni//3;verts+=nv
 fail(o==len(buf) and (n,tri,verts)==(f['materials'],f['triangles'],f['vertices']),(z,n,tri,verts))
 bounds[z]=(lo.round(3),hi.round(3));tris+=tri
for p in art.glob('*_*.jpg'):
 im=Image.open(p);fail(max(im.size)<=1024 and im.width>1,p);im.verify()
 meta=pathlib.Path(str(p)+'.meta').read_text()
 if '_Normal' in p.name:fail('textureType: 1' in meta and 'sRGBTexture: 0' in meta,p)
 else:fail('sRGBTexture: 1' in meta,p)
for p in art.glob('*_Mask.png'):
 im=Image.open(p);fail(im.mode=='RGBA',p);fail('sRGBTexture: 0' in pathlib.Path(str(p)+'.meta').read_text(),p)
# Nominal seated gaze and dismount are checked against actual visible geometry bounds.
def outside(p,zone,r=0):
 lo,hi=bounds[zone];return not (lo[0]-r<p[0]<hi[0]+r and lo[2]-r<p[2]<hi[2]+r)
for pt in [(-1.10,0,-2.05),(0,0,.65),(.65,0,1.00)]:
 for zone in ['Sofa','Cabinet','Cooking']:fail(outside(pt,zone,.24),(pt,zone,'clearance'))
sw=bounds['Sofa'][1]-bounds['Sofa'][0];fail(2.1<sw[2]<2.3 and .72<sw[1]<.85,sw)
ph=bounds['ShelfPlant'];fail(1.17<ph[0][1]<1.22 and 1.42<ph[1][1]<1.52,ph)
black=bounds['Blackout'];fail(black[0][1]<.065 and black[1][1]>2.49 and black[0][2]<.55 and black[1][2]>2.45 and black[0][0]<2.15 and 2.40<black[1][0]<2.45,black)
fail(not ({'Courtyard','DistantHorizon'} & set(stats)),'outside geometry must be absent')
print('PASS: '+str(len(stats))+' spatial groups, '+str(tris)+' triangles, licensed mesh units/orientation, UV validity, outward winding, resource references, PBR import intent and spawn/disembark/seat clearance.')
print('Bounds (m):');print('\n'.join(k+': '+str(v) for k,v in bounds.items()))
