"""Re-finish the photographed CC0 oak, retaining the actual plank alignment, pores and light variation."""
from pathlib import Path
import numpy as np,json,sys
from PIL import Image
r=Path(sys.argv[1]);cfg=json.loads((r/'SurfaceFinishPalette.txt').read_text())
def linear(v):return np.where(v<=.04045,v/12.92,((v+.055)/1.055)**2.4)
def encoded(v):return np.where(v<.0031308,12.92*v,1.055*v**(1/2.4)-.055)
raw=linear(np.asarray(Image.open(r/'OakFloor_Color.jpg').convert('RGB')).astype('float32')/255)
lum=raw@np.array([.2126,.7152,.0722],dtype='float32')
median=np.median(lum);chrom=raw/np.maximum(lum[:,:,None],.002);chrom_med=np.median(chrom.reshape(-1,3),axis=0)
for choice in cfg['floor'][1:]:
 target=linear(np.frombuffer(bytes.fromhex(choice['albedo'][1:]),dtype='B')/255)
 gain=np.maximum(.015,lum/median)**choice['contrast']
 # Retain grain, pores, board seams and a restrained amount of source chroma; no flat fill.
 chroma=(np.clip(chrom/chrom_med,.64,1.5))**.16
 result=np.uint8(np.rint(255*encoded(np.clip(gain[:,:,None]*target*chroma,0,1))))
 path=r/(choice['map']+'.jpg');Image.fromarray(result).save(path,quality=(100 if choice['id']=='charcoal' else 98),optimize=True,subsampling=0)
 med=np.median(np.asarray(Image.open(path)).reshape(-1,3),axis=0);print(choice['id'],bytes(int(v) for v in med).hex(),path.stat().st_size)
