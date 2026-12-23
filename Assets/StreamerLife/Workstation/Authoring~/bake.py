from pathlib import Path
import numpy as np, json, struct, gzip, hashlib, sys, os, re, math
from scipy.spatial.transform import Rotation
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
from PIL import Image,ImageOps
CACHE=Path(os.environ["STL_ASSET_CACHE"]).resolve()
ROOT=Path(__file__).resolve().parents[1]
class Geo:
 def __init__(s,file):
  s.path=CACHE/'unpacked'/file;s.slug=file;s.d=json.loads((s.path/'raw.gltf').read_text());d=s.d;s.buf=(s.path/'raw.bin').read_bytes() if (s.path/'raw.bin').exists() else (s.path/d['buffers'][0]['uri']).read_bytes()
  s.parts=[]
  def walk(i,parent):
   n=d['nodes'][i];mat=np.eye(4)
   if 'matrix' in n:mat=np.array(n['matrix']).reshape(4,4).T
   else:
    mat[:3,3]=n.get('translation',[0,0,0]);mat[:3,:3]=Rotation.from_quat(n.get('rotation',[0,0,0,1])).as_matrix()@np.diag(n.get('scale',[1,1,1]))
   mat=parent@mat
   if 'mesh' in n:
    msh=d['meshes'][n['mesh']]
    for j,p in enumerate(msh['primitives']):
     a=p['attributes'];pos=s.acc(a['POSITION'])@mat[:3,:3].T+mat[:3,3];norm=s.acc(a['NORMAL'])@np.linalg.inv(mat[:3,:3]);norm/=np.maximum(1e-8,np.linalg.norm(norm,axis=1)[:,None])
     tex=s.acc(a['TEXCOORD_0']) if 'TEXCOORD_0'in a else np.zeros((len(pos),2));idx=s.acc(p['indices']).reshape(-1,3).astype(int) if 'indices'in p else np.arange(len(pos)).reshape(-1,3)
     # Unsigned glTF UV is top-left. Unity imported Texture2D uses bottom-left origin.
     pos[:,2]*=-1;norm[:,2]*=-1;tex[:,1]=1-tex[:,1]
     # Unity front triangles clockwise as viewed from front. The cooker reverses the winding in its packed Unity mesh.
     s.parts.append((n.get('name','mesh'),p.get('material',0),pos,norm,tex,idx))
   for child in n.get('children',[]):walk(child,mat)
  for n in d['scenes'][d.get('scene',0)]['nodes']:walk(n,np.eye(4))
 def acc(s,i):
  a=s.d['accessors'][i];view=s.d['bufferViews'][a['bufferView']];ct=a['componentType'];ty={5120:'i1',5121:'u1',5122:'<i2',5123:'<u2',5125:'<u4',5126:'<f4'}[ct];cty=np.dtype(ty);nc={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']]
  ar=np.ndarray(shape=(a['count'],nc),dtype=ty,buffer=s.buf,offset=view.get('byteOffset',0)+a.get('byteOffset',0),strides=(view.get('byteStride',cty.itemsize*nc),cty.itemsize)).astype(float)
  if a.get('normalized',False):ar=np.maximum(-1,ar/np.iinfo(cty).max)
  return ar
def parts(g):
 for name,mi,v,n,uv,t in g.parts:
  # Recover disconnected manufactured parts across author split seams. Rounded keys join equal positions.
  _,rev=np.unique(np.round(v,5),axis=0,return_inverse=True)
  mapped=rev[t]; edges=np.concatenate([mapped[:,[0,1]],mapped[:,[1,2]]])
  graph=coo_matrix((np.ones(len(edges)),(edges[:,0],edges[:,1])),shape=(1+rev.max(),)*2).tocsr()
  num,labels=connected_components(graph,directed=False)
  fgroups=labels[mapped[:,0]]
  for l in np.unique(fgroups):
   sub=t[fgroups==l]; vs,rem=np.unique(sub.reshape(-1),return_inverse=True);yield name,mi,v[vs],n[vs],uv[vs],rem.reshape(-1,3)
if __name__=='__main__':
 for slug in sys.argv[1:]:
  g=Geo(slug);print('\n',slug)
  for i,(name,mi,v,n,u,t) in enumerate(parts(g)):
   if len(t)<10:continue
   if any(x in slug for x in ['microphone','office-desk','cardboard']):print(f'{i:3} {name:23s} tris{len(t):4} {v.min(0).round(3)} .. {v.max(0).round(3)}')
  for name,mi,v,n,u,t in g.parts:print('node',name,len(t),v.min(0).round(3),v.max(0).round(3))
