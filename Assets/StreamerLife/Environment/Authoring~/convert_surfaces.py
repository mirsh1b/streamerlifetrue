"""Pack Poly Haven glTF ARM into HDRP M/AO/Detail/S, preserving linear channels.
Run beside the download cache with Python 3 + Pillow. Input/outputs stay offline."""
from pathlib import Path
import struct,json,sys,io,hashlib
from PIL import Image,ImageOps
CACHE=Path(sys.argv[1]); OUT=Path(sys.argv[2]);OUT.mkdir(exist_ok=True,parents=True)
def pack(name,base,normal,arm,limit=1024,opacity=None):
 def fit(path):
  im=Image.open(path);im.thumbnail((limit,limit),Image.Resampling.LANCZOS);return im
 col=fit(base)
 if opacity:
  col=col.convert('RGBA');col.putalpha(fit(opacity).convert('L'));col.save(OUT/(name+'_Color.png'),optimize=True)
 else:col.convert('RGB').save(OUT/(name+'_Color.jpg'),quality=92,optimize=True,subsampling=0)
 fit(normal).convert('RGB').save(OUT/(name+'_Normal.jpg'),quality=94,optimize=True,subsampling=0)
 ao,rough,metal=fit(arm).convert('RGB').split()
 Image.merge('RGBA',(metal,ao,Image.new('L',ao.size,255),ImageOps.invert(rough))).save(OUT/(name+'_Mask.png'),optimize=True)
for nm,game,size in [('wood','OakFloor',1024),('wall','Plaster',512)]:
 p=CACHE/nm;pack(game,p/'Diffuse.jpg',p/'nor_gl.jpg',p/'arm.jpg',size)
for nm,game,size in [('plant','Plant',512),('electric_stove','Stove',1024),('vintage_electric_kettle','Kettle',512),('pot_enamel_01','Pot',512),('modern_ceiling_lamp_01','Globe',512),('drawer_cabinet','Console',1024)]:
 p=CACHE/nm/'textures'
 if not p.exists():continue
 def pick(*opts):
  for key in opts:
   res=list(p.glob('*'+key+'*'))
   if res:return res[0]
 color=pick('_diff','_basecolor');normal=pick('_nor_gl');arm=pick('_arm')
 if color and normal and arm:pack(game,color,normal,arm,size)
# Material atlas for CC BY licensed sofa: AO is unique UV, repeated micro-normal is remapped offline.
f=open(CACHE/'sofa.glb','rb');f.seek(12);size,tag=struct.unpack('<II',f.read(8));d=json.loads(f.read(size));sz,tag=struct.unpack('<II',f.read(8));b=f.read(sz)
def glb_image(texture):
 view=d['bufferViews'][d['images'][d['textures'][texture]['source']]['bufferView']];off=view.get('byteOffset',0)
 return Image.open(io.BytesIO(b[off:off+view['byteLength']]))
fm=next(m for m in d['materials'] if m.get('occlusionTexture') and m.get('normalTexture'))
ao=glb_image(fm['occlusionTexture']['index']).convert('L').resize((512,512),Image.Resampling.LANCZOS)
Image.merge('RGBA',(Image.new('L',ao.size,0),ao,Image.new('L',ao.size,255),Image.new('L',ao.size,75))).save(OUT/'Sofa_Mask.png',optimize=True)
# Bake 5:1 tiling into normal map, preserving separate 1:1 AO UVs in HDRP Lit.
im=glb_image(fm['normalTexture']['index']).convert('RGB')
tile=im.resize((205,205),Image.Resampling.LANCZOS);dst=Image.new('RGB',(1025,1025))
for x in range(5):
 for y in range(5):dst.paste(tile,(205*x,205*y))
dst.resize((1024,1024),Image.Resampling.LANCZOS).save(OUT/'Sofa_Normal.jpg',quality=92,optimize=True,subsampling=0)
print('Delivered textures:',[(p.name,p.stat().st_size) for p in sorted(OUT.glob('*')) if p.suffix in ('.jpg','.png')])
