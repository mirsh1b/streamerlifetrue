"""A single personal card: adapt an actual CC0 Poly Haven office notepad and sketch the original local channel identity."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
from scipy.ndimage import map_coordinates
import numpy as np, json, math
import buildset as b
src=b.CACHE/'unpacked/office-notepads'
g=b.source('office-notepads');selected=next(e for e in g.parts if e[0]=='office_notepads_note_sheet');_,mi,v,n,old,t=selected
vs=v.copy();x0,y0,z0=vs.min(0);sx,_,sz=vs.max(0)-vs.min(0);uu=(vs[:,0]-x0)/sx;ww=(vs[:,2]-z0)/sz;uv=np.stack([uu,ww],axis=-1)
vs[:,0]-=x0+sx*.5;vs[:,2]-=z0+sz*.5
# A softly raised corner catches one highlight; it is still paper on a desk, not a curled scroll.
q=np.clip((uu-.60)/.4,0,1);z=np.clip((ww-.56)/.44,0,1);vs[:,1]+=.0019*q*q*z*z
n=np.stack([-2*.0019*q*z*z/(.4*sx),np.ones_like(q),-2*.0019*z*q*q/(.44*sz)],axis=-1);n/=np.linalg.norm(n,axis=1)[:,None]
w,h=768,440;U,V=np.meshgrid((np.arange(w)+.5)/w,1-(np.arange(h)+.5)/h)
pu,pv=np.linalg.lstsq(np.c_[uu,ww,np.ones_like(uu)],old,rcond=None)[0].T
O=pu[0]*U+pu[1]*V+pu[2];Q=pv[0]*U+pv[1]*V+pv[2]
def sample(i):
 im=np.array(Image.open(src/('t%d.png'%i)).convert('RGB')).astype(float)/255.
 return np.stack([map_coordinates(im[:,:,k],[(1-Q)*(im.shape[0]-1),O*(im.shape[1]-1)],order=1,mode='nearest')for k in range(3)],axis=-1)
color=Image.fromarray(np.uint8(np.clip(sample(1),0,1)*255),'RGB');layer=Image.new('RGBA',color.size);d=ImageDraw.Draw(layer)
font=ImageFont.truetype(str(b.CACHE/'Caveat.ttf'),100);small=ImageFont.truetype(str(b.CACHE/'Caveat.ttf'),43)
d.text((42,33),'Тихая волна',font=font,fill=(38,54,76,225));d.text((334,320),'набросок заставки',font=small,fill=(53,62,70,162))
for offset,alpha in [(0,180),(3,72)]:
 line=[]
 for i in range(644):
  x=55+i;u=i/643;en=np.exp(-((u-.47)/.24)**2);y=250+en*(44*math.sin(11*math.pi*u)+11*math.sin(27*math.pi*u));y+=offset+.8*math.sin(i*.22)
  line.append((x,y))
 d.line(line,fill=(41,75,97,alpha),width=3)
# A grease-pencil revision and a small date-less margin mark distinguish it from another checklist.
d.line([(67,157),(243,151),(391,157)],fill=(50,66,79,115),width=2);d.arc((612,38,690,111),-40,235,fill=(49,73,91,175),width=3)
color=Image.alpha_composite(color.convert('RGBA'),layer).convert('RGB');color.save(b.TEX/'paper_station_id_albedo.jpg',quality=94,subsampling=0,optimize=True)
norm=sample(0)*2-1;nn=np.stack([norm[:,:,1],-norm[:,:,0],norm[:,:,2]],axis=-1);nn[:,:,:2]*=.6;nn/=np.maximum(np.linalg.norm(nn,axis=-1,keepdims=True),.0001)
Image.fromarray(np.uint8(np.clip(nn*.5+.5,0,1)*255)).resize((384,220),Image.Resampling.LANCZOS).save(b.TEX/'paper_station_id_normal.jpg',quality=92,subsampling=0,optimize=True)
(b.TEX/'PaperStationId.stmat').write_text('{"baseColor":[1,1,1,1],"metal":0,"smooth":0.16,"albedo":"paper_station_id_albedo.jpg","normal":"paper_station_id_normal.jpg","mask":"","twoSided":true}\n')
b.write('StationSketch',[('PaperStationId',(vs,n,uv,t))])
# The source monitor's blank panel does not carry texture UVs. Actually author a rectangular UV map on its real screen.
s='desktop-monitor';res=[]
for name,mi,v,n,uv,t in b.source(s).parts:
 if name not in ('stand','display','screen'):continue
 v,n=b.tr(scale=.578/.59780002)(0,v,n)
 if name=='screen':
  uv=np.stack([(v[:,0]-v[:,0].min())/(v[:,0].max()-v[:,0].min()),(v[:,1]-v[:,1].min())/(v[:,1].max()-v[:,1].min())],axis=-1)
 res.append((b.matname(s,mi),(v,n,uv,t)))
b.write('Monitor',res)
