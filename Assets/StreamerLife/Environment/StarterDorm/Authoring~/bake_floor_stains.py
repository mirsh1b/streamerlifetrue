"""Recolor the *dorm's* CC0 boards. No copied comfort oak, UVs, normals, roughness or masks.
Usage: python3 bake_floor_stains.py [environment root]
"""
from pathlib import Path
import numpy as np,json,sys,hashlib,re
from PIL import Image
root=Path(sys.argv[1]) if len(sys.argv)>1 else Path(__file__).resolve().parents[2]
comfort=root/'Resources/ApartmentArt';dorm=root/'Resources/StarterDorm'
cfg=json.loads((comfort/'SurfaceFinishPalette.txt').read_text())
def linear(v):return np.where(v<=.04045,v/12.92,((v+.055)/1.055)**2.4)
def encoded(v):return np.where(v<.0031308,12.92*v,1.055*np.power(v,1/2.4)-.055)
raw=linear(np.asarray(Image.open(dorm/'Boards_Color.jpg').convert('RGB')).astype('f')/255)
lum=raw@np.array([.2126,.7152,.0722],dtype='f');median=np.median(lum)
chrom=raw/np.maximum(.002,lum[:,:,None]);chrom_med=np.median(chrom.reshape(-1,3),axis=0)
for choice in cfg['floor'][1:]:
 target=linear(np.frombuffer(bytes.fromhex(choice['albedo'][1:]),dtype='B')/255.)
 gain=np.maximum(.015,lum/median)**choice['contrast']
 a=np.uint8(np.rint(255*encoded(np.clip(gain[:,:,None]*target*(np.clip(chrom/chrom_med,.64,1.5)**.13),0,1))))
 path=dorm/(choice['map']+'.jpg');Image.fromarray(a).save(path,quality=90,optimize=True,subsampling=0)
 meta='\n'.join(x.rstrip() for x in (dorm/'Boards_Color.jpg.meta').read_text().splitlines())+'\n';g=hashlib.sha256(('streamer-dorm-stain/'+path.name).encode()).hexdigest()[:32]
 path.with_name(path.name+'.meta').write_text(re.sub(r'guid: [a-f0-9]{32}','guid: '+g,meta,count=1))
 # Pixelwise correspondence with the source is important, not just median hue. Never
 # resample, offset or drop worn board edges. Exact channel quantization tolerance.
 c=linear(np.asarray(Image.open(path)).astype(float)/255.);y=c@np.array([.2126,.7152,.0722])
 assert lum.shape==y.shape and np.corrcoef(lum.ravel(),y.ravel())[0,1]>.96
 print(choice['id'],bytes(int(x)for x in np.median(np.asarray(Image.open(path)).reshape(-1,3),axis=0)).hex(),path.stat().st_size)
