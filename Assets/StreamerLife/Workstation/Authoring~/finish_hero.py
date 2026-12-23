"""Refine art after the first real CPU render. Cook source assets, not a cosmetic paintover."""
import json, os, numpy as np
from PIL import Image,ImageOps
from pathlib import Path
import buildset as b
from scipy.ndimage import map_coordinates
S=b.TEX
scan=b.CACHE
p=S/'desktop-monitor_screen.stmat';d=json.loads(p.read_text());d['smooth']=.73;p.write_text(json.dumps(d,separators=(',',':'))+'\n')
def grille():
 # Replace the two continuous source pop-filter films with actual submillimetre woven threads.
 # Tensioned, slightly bowed mesh; empty space is geometric, so the real capsule/light can show through.
 v=[];n=[];u=[];t=[];R=.073
 for vertical in [True,False]:
  for lane in range(-39,40):
   q=lane*.00183
   full=np.sqrt(max(0,(R-.0004)**2-q*q));r=.000265
   if full<=.001:continue
   start=len(v)
   for k in range(7):
    an=-full+2*full*k/6
    for side in (-1,1):
     a,b0=(q+side*r,an) if vertical else (an,q+side*r)
     zz=-.645+.0015*(1-(a*a+b0*b0)/(R*R))+(.00010 if vertical else -.00010)
     v.append([a+.24,b0+.49,zz]);n.append([-.003*a/(R*R),-.003*b0/(R*R),-1]);u.append([.5+a/(2*R),.5+b0/(2*R)])
   for k in range(6):
    i=start+k*2
    if vertical:t.extend([(i,i+1,i+3),(i,i+3,i+2)])
    else:t.extend([(i,i+3,i+1),(i,i+2,i+3)])
 return np.asarray(v),np.array(n)/np.linalg.norm(n,axis=1)[:,None],np.array(u),np.array(t)
s='microphone-set'
arm=list(b.geom(s,list(range(60,107)),b.tr(center=(.45,.74,.35))));arm.append(('microphone-set_microphone_set_pop',grille()));b.write('StudioMic',arm)
# Ash veneer is a photographed, modular one-metre PBR scan; top and edges share true-mm scale.
W,H=1536,768
x=(np.arange(W)+.5)/W*1.40-.70;z=.35-(np.arange(H)+.5)/H*.70
X,Z=np.meshgrid(x,z);im=np.array(Image.open(scan/'ash_Diffuse.jpg').resize((320,320)),float)
dx=np.mean(np.abs(np.diff(im,axis=1)));dy=np.mean(np.abs(np.diff(im,axis=0)));rotate=dx>dy
# align the long grain with the wide plank
a,c=(Z+.44,-X+.55) if rotate else (X+.41,Z+.57)
def sample(img):
 im=np.array(Image.open(img).convert('RGB')).astype(np.float32)/255
 yi=((1-c)%1)*im.shape[0];xi=(a%1)*im.shape[1]
 out=np.stack([map_coordinates(im[:,:,j],[yi,xi],order=1,mode='grid-wrap')for j in range(3)],axis=-1)
 return out
rgb=sample(scan/'ash_Diffuse.jpg');normal=sample(scan/'ash_nor_gl.jpg')*2-1;arm=sample(scan/'ash_arm.jpg')
if rotate:normal=np.stack([-normal[:,:,1],normal[:,:,0],normal[:,:,2]],axis=-1)
radius=np.sqrt((X-.545)**2+(Z-.101)**2);shadow=1-np.clip((radius-.064)/.008,0,1);rim=np.exp(-((radius-.070)/.0019)**2)
wrist=np.exp(-(((X+.025)/.17)**2+((Z+.257)/.055)**2))
rgb=np.clip(rgb*np.expand_dims(1+.040*shadow-.032*rim+.008*wrist,-1),0,1)
normals=normal.copy();normals[:,:,:2]*=.48;normals/=np.maximum(np.linalg.norm(normals,axis=-1,keepdims=True),.0001)
Image.fromarray(np.uint8(rgb*255)).save(S/'ash_veneer_albedo.jpg',quality=92,optimize=True,subsampling=0)
Image.fromarray(np.uint8(np.clip(normals*.5+.5,0,1)*255)).save(S/'ash_veneer_normal.jpg',quality=95,optimize=True,subsampling=0)
ao=np.clip(arm[:,:,0],.72,1);rough=np.clip(.56+.29*(arm[:,:,1]-.5)-.034*wrist-.023*shadow,.39,.73)
mask=np.stack([np.zeros_like(ao),ao,np.zeros_like(ao),1-rough],axis=-1);Image.fromarray(np.uint8(mask*255),'RGBA').resize((1024,512),Image.Resampling.LANCZOS).save(S/'ash_veneer_mask.png',optimize=True)
(S/'AshDesktop.stmat').write_text(json.dumps(dict(baseColor=[1,1,1,1],metal=1,smooth=1,albedo='ash_veneer_albedo.jpg',normal='ash_veneer_normal.jpg',mask='ash_veneer_mask.png',twoSided=False),separators=(',',':'))+'\n')
s='office-desk';desk=[i for i,(_,mi,v,*_) in enumerate(b.segmented(s)) if v[:,1].max()<.741];pieces=[]
for i in desk:
 (name,mi,v,n,uv,t)=b.segmented(s)[i]
 if i==0:
  # Edge band follows the grain around all four sides. Top UV exactly tracks the old mic's physical base.
  tex=np.column_stack(((v[:,0]+.70)/1.40,(v[:,2]+.35)/.70));front=np.abs(n[:,2])>.63;side=np.abs(n[:,0])>.63
  tex[front,1]=.042+(v[front,1]-.715)/.70
  tex[side,0]=(v[side,2]+.35)/1.40+.16;tex[side,1]=.082+(v[side,1]-.715)/.70
  pieces.append(('AshDesktop',(v,n,tex,t)))
 else:pieces.append((b.matname(s,mi),(v,n,uv,t)))
b.write('Desk',pieces)
