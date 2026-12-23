from bake import *
from collections import defaultdict
from functools import lru_cache
import shutil
RES=ROOT/'Resources/Workstation';TEX=ROOT/'Surfaces'; RES.mkdir(parents=True,exist_ok=True);TEX.mkdir(parents=True,exist_ok=True)
@lru_cache(None)
def source(slug):return Geo(slug)
@lru_cache(None)
def segmented(slug):return list(parts(source(slug)))
def texindex(g,i):
 tx=g.d['textures'][i];return tx.get('source',tx.get('extensions',{}).get('KHR_texture_basisu',{}).get('source'))
def matname(slug,i):return re.sub(r'[^A-Za-z0-9_-]','_',slug+'_'+source(slug).d['materials'][i]['name'])
def makemat(slug,i):
 g=source(slug);m=g.d['materials'][i];p=m.get('pbrMetallicRoughness',{});key=matname(slug,i);name=re.sub(r'[^A-Za-z0-9_-]','_',slug)
 out=dict(baseColor=p.get('baseColorFactor',[1,1,1,1]),metal=p.get('metallicFactor',1),smooth=1-p.get('roughnessFactor',1),albedo='',normal='',mask='',twoSided=m.get('doubleSided',False))
 # Source MR maps in tevy assets use ORM; base colors outside textures are linear glTF factors.
 for slot,dat in [('albedo',p.get('baseColorTexture')),('normal',m.get('normalTexture')),('mask',p.get('metallicRoughnessTexture'))]:
  if not dat:continue
  idx=texindex(g,dat['index']);img=Image.open(g.path/('t%d.png'%idx)).convert('RGB'); dim=1536 if slug in ['mechanical-keyboard','gaming-mouse'] and slot=='albedo' else 1024
  if slug=='office-desk' or slug=='microphone-set':dim=1024
  img.thumbnail((dim,dim),Image.Resampling.LANCZOS)
  dst=(name+'_'+str(idx)+'_'+slot+('.png' if slot=='mask' else '.jpg'))
  if slot=='mask':
   r,gr,b=img.split();img=Image.merge('RGBA',(b,r,Image.new('L',img.size,0),ImageOps.invert(gr)));img.save(TEX/dst,optimize=True)
  else:img.save(TEX/dst,'JPEG',quality=94 if slot=='albedo' else 96,subsampling=0,optimize=True)
  out[slot]=dst
 # No zero-smoothness multiplier on a textured HDRP mask; ranges remap actual values.
 if out['mask']:out['metal']=1;out['smooth']=1
 (TEX/(key+'.stmat')).write_text(json.dumps(out,separators=(',',':'))+'\n')
def geom(slug,indices=None,transform=None,nodes=None):
 src=segmented(slug) if indices is not None else source(slug).parts
 for i,(name,mi,v,n,uv,t) in enumerate(src):
  if indices is not None and i not in indices:continue
  if nodes is not None and name not in nodes:continue
  v=v.copy();n=n.copy()
  if transform is not None:v,n=transform(i,v,n)
  yield matname(slug,mi),(v,n,uv,t)
def write(name,items):
 groups=defaultdict(list)
 for mat,(v,n,uv,t) in items:groups[mat].append((v,n,uv,t))
 out=bytearray(b'STW1'+struct.pack('<i',len(groups)))
 for mat,mesh in groups.items():
  m=mat.encode();out+=struct.pack('<i',len(m))+m
  vs=[];ns=[];uvs=[];ts=[];count=0
  for v,n,uv,t in mesh:vs.append(v);ns.append(n);uvs.append(uv);ts.append(t[:,[0,2,1]]+count);count+=len(v)
  v,n,uv,t=map(np.concatenate,(vs,ns,uvs,ts)); assert len(v)<65536
  def pack(data):
   low=data.min(0);high=data.max(0);rng=high-low;return np.concatenate((low,rng)).astype('<f4').tobytes(),np.uint16(np.round((data-low)/np.where(rng<1e-10,1,rng)*65535)).astype('<u2').tobytes()
  hd1,vb=pack(v);hd2,ub=pack(uv);out+=struct.pack('<ii',len(v),t.size)+hd1+hd2+vb+np.int16(np.round(np.clip(n,-1,1)*32767)).astype('<i2').tobytes()+ub+t.astype('<u2').tobytes()
 (RES/(name+'.stmesh')).write_bytes(gzip.compress(out,compresslevel=8,mtime=0))
 print(name,len(out),len((RES/(name+'.stmesh')).read_bytes()))
def tr(scale=1,shift=(0,0,0),center=(0,0,0),yaw=0):
 r=Rotation.from_euler('y',yaw,degrees=True).as_matrix()
 def f(i,v,n):return (v-np.array(center))*scale@r.T+np.array(shift),n@r.T
 return f
def cook_models():
 for slug in ['office-desk','office-chair','mechanical-keyboard','gaming-mouse','desktop-monitor','microphone-set','cardboard-boxes','desktop-tower','over-ear-headphones']:
  for i in range(len(source(slug).d['materials'])):makemat(slug,i)
 s='office-desk'
 desk=[i for i,(_,mi,v,*_) in enumerate(segmented(s)) if v[:,1].max()<.741]; write('Desk',geom(s,desk));write('Lamp',geom(s,[7,9,10,11,14,15],tr(center=(-.56,.74,.2),yaw=45)));write('Mug',geom(s,range(94,98),tr(center=(.48,.74,.04))))
 write('Chair',geom('office-chair',transform=tr(yaw=180)))
 write('Keyboard',geom('mechanical-keyboard'))
 write('Mouse',geom('gaming-mouse'))
 write('Monitor',geom('desktop-monitor',nodes=['stand','display','screen'],transform=tr(scale=.578/.59780002)))
 write('Tower',geom('desktop-tower'));write('Headphones',geom('over-ear-headphones',nodes=['headphones']))
 s='microphone-set'
 def old(i,v,n):
  v-=np.array([-.25,0,.05])
  if i==40:v[:,0]*=.52;v[:,2]*=.52;v[:,1]*=.6
  elif i in [47,51,45,54,52]:v[:,1]=.027+(v[:,1]-.04)*.108
  else:v[:,1]-=1.264
  return v,n
 write('OldMic',geom(s,[40,42,43,44,45,46,47,48,50,51,52,54],old))
 # Boom reaches inward from the left rear edge, with the longer arm facing the player's mouth.
 write('StudioMic',geom(s,list(range(60,107))+[111,112],tr(center=(.45,.74,.35))))
 write('Parcel',geom('cardboard-boxes',[0],tr(scale=.62)))

if __name__=='__main__':cook_models()
