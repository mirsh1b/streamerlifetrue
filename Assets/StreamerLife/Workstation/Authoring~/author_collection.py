"""Decode source vertex palette, separate the actual CC0 pad from mouse, render original channel prints on licensed weave."""
import buildset as b, numpy as np, math,json
from PIL import Image,ImageDraw,ImageFilter
from pathlib import Path
src=b.ROOT/'Resources/Workstation/Mats';src.mkdir(exist_ok=True,parents=True)
def surface(name,base,metal,smooth,path=b.TEX,albedo='',normal='',mask=''):
 (path/(name+'.stmat')).write_text(json.dumps(dict(baseColor=[*map(float,base),1],metal=metal,smooth=smooth,albedo=albedo,normal=normal,mask=mask,twoSided=False),separators=(',',':'))+'\n')
# Four real uniform COLOR_0 families on the CAD source. HDRP/Lit doesn't implicitly multiply vertex colors.
g=b.source('desktop-tower');data={n['name']:n for n in g.d['nodes']if 'mesh'in n};tower=[]
for label,mi,v,n,uv,t in g.parts:
 prim=g.d['meshes'][data[label]['mesh']]['primitives'][0];C=np.unique(g.acc(prim['attributes']['COLOR_0']),axis=0);assert len(C)==1
 mat,m,s=('CaseSteel',.10,.44) if label=='case' or label.startswith('bay') else (('CaseABS',0,.33) if label=='front' else (('CaseIndicator',.15,.59) if label in ('power','led') else ('CaseRubber',0,.27)))
 surface(mat,C[0],m,s);tower.append((mat,(v,n,uv,t)))
b.write('Tower',tower)
# Preserve source mouse, USB cable, materials and author LOD. Only remove the pad node from each variant.
mainOut=b.RES
for lodname,folder in [('gaming-mouse',b.RES),('gaming-mouse-l1',b.ROOT/'Resources/WorkstationLod')]:
 b.RES=folder;b.write('Mouse',[(b.matname('gaming-mouse',mi),(v,n,uv,t)) for node,mi,v,n,uv,t in b.source(lodname).parts if node!='mouse_pad'])
b.RES=mainOut
cloth=b.source('gaming-mouse');pad=[p for p in cloth.parts if p[0]=='mouse_pad']
for key,sx,sz in [('MousePadStarter',.265,.204),('MousePadSmall',.340,.270),('MousePadDesk',1.100,.460)]:
 out=[]
 for node,mi,v,n,uv,t in pad:
  v=v.copy();n=n.copy();sc=np.array([sx/.45,1.,sz/.40]);v*=sc;n/=sc;n/=np.maximum(np.linalg.norm(n,axis=1,keepdims=True),.0001)
  # The starter keeps the author's original, unprinted fabric. Purchased faces use original hand-drawn game artwork.
  if mi==2 and key!='MousePadStarter':uv=np.c_[v[:,0]/sx+.5,v[:,2]/sz+.5]
  out.append((b.matname('gaming-mouse',mi),(v,n,uv,t)))
 b.write(key,out)
samples=Image.open(cloth.path/'t4.png').convert('RGB');print('cloth image',samples.size)
# One repeatable square of actual CC0 cloth. Retain the source fibre response beneath printed ink.
srcTex=np.array(samples.resize((256,256)),dtype=float);lum=srcTex.mean(2);lum=(lum-lum.mean())/max(1e-8,lum.std());rng=np.random.default_rng(42)
colors={'ink':((43,46,48),(57,59,61),(77,78,77)),'wave':((33,53,60),(56,93,97),(105,148,140)),'grid':((42,47,58),(72,80,98),(122,138,150)),'amber':((74,49,39),(130,82,52),(181,125,75))}
for form,w,h in [('small',544,432),('desk',1056,448)]:
 X,Y=np.meshgrid(np.linspace(0,1,w),np.linspace(0,1,h));rep=4 if form=='small' else 12;Z=lum[(Y*(h/w)*rep*256).astype(int)%256,(X*rep*256).astype(int)%256]
 for name,(bg,mid,hi) in colors.items():
  if name=='ink':field=.08+.21*np.exp(-((X-.05)/.052)**2)
  elif name=='wave':
   waves=6.*Y+1.25*np.sin(1.8*math.pi*X+.32)+.33*np.sin(6*X+7*Y)+.26*np.cos(11*X-3.5*Y);phase=np.abs(np.sin(np.pi*waves));field=.10+.74*np.exp(-(phase/.105)**2)*(.23+.77*X)
  elif name=='grid':
   gx=np.abs(np.sin(math.pi*(X*(20 if form=='desk' else 8)+.24)));gy=np.abs(np.sin(math.pi*(Y*8+.4)));field=.10+.34*np.exp(-(np.minimum(gx,gy)/.08)**2)+.32*np.exp(-((gx/.17)**2+(gy/.17)**2))
  else:
   wave=(X*1.17+.77*Y-.93);field=.09+.46*np.exp(-(wave/.087)**2)+.30*np.exp(-((wave+.13)/.017)**2)+.34*np.exp(-((wave-.16)/.026)**2)
  f=np.clip(field,0,1);im=(1-f[:,:,None])*bg+f[:,:,None]*hi;im*=np.clip(.995+.034*Z,.83,1.15)[:,:,None]
  I=Image.fromarray(np.uint8(np.clip(im,0,255)));dr=ImageDraw.Draw(I);m=round(h*.058);lc=tuple(int((k+l)*.5)for k,l in zip(mid,hi));length=round(w*.065)
  # Three small woven-looking registration bars; no third-party marks or fake brand logos.
  for j,n in enumerate([1.,.61,.34]):dr.line((m,h-m-j*3,m+int(length*n),h-m-j*3),fill=lc,width=1)
  al=f'{form}_{name}_albedo.jpg';I.save(src/al,quality=91,subsampling=0,optimize=True)
  surface(f'mat_{form}_{name}',[1,1,1],1,1,src,al,f'{form}_cloth_normal.jpg',f'{form}_cloth_mask.png')
 nmap=Image.open(cloth.path/'t3.png').convert('RGB').resize((160,160),Image.Resampling.LANCZOS);orm=Image.open(cloth.path/'t5.png').convert('RGB').resize((160,160),Image.Resampling.LANCZOS)
 tileN=np.asarray(nmap);tileM=np.asarray(orm);mw=432 if form=='desk' else 272;mh=184 if form=='desk' else 216
 xx,yy=np.meshgrid(np.arange(mw),np.arange(mh));tx=(xx*.81).astype(int)%160;ty=(yy*.81).astype(int)%160;nr=tileN[ty,tx].astype(float);nr[:,:,:2]=127.5+(nr[:,:,:2]-127.5)*.64
 Image.fromarray(nr.astype('uint8')).save(src/f'{form}_cloth_normal.jpg',quality=92,optimize=True)
 M=tileM[ty,tx];mix=np.stack([np.zeros((mh,mw)),M[:,:,0],np.zeros((mh,mw)),np.clip(255-M[:,:,1],16,83)],axis=-1).astype('uint8');Image.fromarray(mix,'RGBA').save(src/f'{form}_cloth_mask.png',optimize=True)
 # Small and long realistic envelopes use the same sourced cartons and a correct own Russian contents slip.
 from PIL import ImageFont
 font=lambda n:ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf',n)
 img=Image.new('RGB',(480,260),(215,209,187));d=ImageDraw.Draw(img);d.rectangle((12,12,468,248),outline=(66,75,68),width=2);d.text((24,23),'ДОСТАВКА / СТУДИЯ',font=font(25),fill=(59,72,65));d.line((24,70,455,70),fill=(63,71,63),width=2)
 d.text((24,84),'КОВРИК ДЛЯ МЫШИ' if form=='small' else 'БОЛЬШОЙ КОВРИК',font=font(27),fill=(49,49,43));d.text((24,144),'34 × 27 см' if form=='small' else '110 × 46 см',font=font(24),fill=(56,65,58));d.text((24,202),'ТКАНЬ  /  НЕ СГИБАТЬ',font=font(17),fill=(76,74,60))
 al='parcel_'+form+'_albedo.jpg';img.save(src/al,quality=92,subsampling=0);surface('Parcel_'+form,[1,1,1],0,.19,src,al)
