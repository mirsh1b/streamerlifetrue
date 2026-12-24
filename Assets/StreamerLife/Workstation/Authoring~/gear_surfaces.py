"""Existing workstation cooker with original GLB PBR maps, actual glass and neutral finishes."""
import json
import numpy as np
from PIL import Image,ImageOps
import buildset as b

def surface(name,base,metal,smooth,normal='',mask='',albedo='',transparent=False,emissive=None,twoSided=False):
 d=dict(baseColor=list(base),metal=metal,smooth=smooth,albedo=albedo,normal=normal,mask=mask,twoSided=twoSided)
 if transparent:d['transparent']=True
 if emissive is not None:d['emissive']=list(emissive)
 (b.TEX/(name+'.stmat')).write_text(json.dumps(d,separators=(',',':'))+'\n')
 return name

def neutralize(image,mode):
 x=np.asarray(image.convert('RGB'),dtype=float)/255.;lum=x@np.array([.2126,.7152,.0722]);y=lum[:,:,None]
 if mode in ('dark','darkcase','darkcamera'):
  scale={'dark':.40,'darkcase':.39,'darkcamera':.34}[mode];a=(.035+scale*y)*np.array([.93,.98,1.02]);a*=.93+.07*y
 elif mode=='silver':a=(.10+.76*y)*np.array([.95,.98,1.01])
 else:a=.90*y+.10*x
 return Image.fromarray(np.uint8(np.clip(a,0,1)*255),'RGB')

def material(slug,mi,mode):
 g=b.source(slug);m=g.d['materials'][mi];p=m.get('pbrMetallicRoughness',{});name='Gear_'+slug.replace('-','_')+'_'+str(mi)
 title=m.get('name','').lower();base=p.get('baseColorFactor',[1,1,1,1]);metal=p.get('metallicFactor',1);smooth=1-p.get('roughnessFactor',1)
 trans=m.get('alphaMode','OPAQUE')=='BLEND';em=None;maps={}
 if trans:
  base=[.72,.80,.85,.11];metal=0;smooth=max(.80,smooth)
 elif 'emissiveFactor'in m and max(m['emissiveFactor'])>.05:
  base=[.05,.065,.09,1];metal=.08;smooth=.52
  em=[.42,2.1,.65] if 'led_green' in title else [3.4,4.3,5.1]
 elif any(c in title for c in ('lavender','mint','pink','lila','cyan','sky','cream')):
  y=float(np.dot(np.array(base[:3]),[.2126,.7152,.0722]));base=[y*.62,y*.66,y*.71,1]
 for k,dat in [('albedo',p.get('baseColorTexture')),('normal',m.get('normalTexture')),('mask',p.get('metallicRoughnessTexture'))]:
  if not dat:continue
  idx=b.texindex(g,dat['index']);im=Image.open(g.path/('t%d.png'%idx)).convert('RGB');im.thumbnail((1024,1024),Image.Resampling.LANCZOS)
  path=name+'_'+k+('.png' if k=='mask' else '.jpg')
  if k=='albedo':im=neutralize(im,mode)
  if k=='mask':
   r,gr,bl=im.split();ao=r if m.get('occlusionTexture',{}).get('index')==dat['index'] else Image.new('L',im.size,255)
   Image.merge('RGBA',(bl,ao,Image.new('L',im.size,0),ImageOps.invert(gr))).save(b.TEX/path,optimize=True)
   metal=1;smooth=1
  else:im.save(b.TEX/path,quality=94,subsampling=0,optimize=True)
  maps[k]=path
 return surface(name,base,metal,smooth,transparent=trans,emissive=em,twoSided=m.get('doubleSided',False),**maps)

def model(slug,mode):
 g=b.source(slug);mats={i:material(slug,i,mode) for i in range(len(g.d['materials']))}
 return [(node,mats[mi],(v.copy(),n.copy(),uv.copy(),t.copy())) for node,mi,v,n,uv,t in g.parts]

def transform(part,scale=(1,1,1),move=(0,0,0),mirror=False,rotation=None):
 v,n,uv,t=part;v=v*np.asarray(scale);n=n/np.asarray(scale)
 if mirror:v[:,0]*=-1;n[:,0]*=-1;t=t[:,[0,2,1]]
 if rotation is not None:v=v@rotation.T;n=n@rotation.T
 v=v+np.asarray(move);n=n/np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-8)
 # Eliminate zero-area source triangles before bounded packing, preserving real visible surface.
 d=np.cross(v[t[:,1]]-v[t[:,0]],v[t[:,2]]-v[t[:,0]]);t=t[np.sum(d*d,axis=1)>1e-22]
 return v,n,uv,t

def bounds(items):
 v=np.concatenate([x[1][0]for x in items]);return v.min(0),v.max(0)
