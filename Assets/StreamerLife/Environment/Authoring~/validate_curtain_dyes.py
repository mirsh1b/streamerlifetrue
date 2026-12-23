"""Verify the opaque shipped fabric, swatches and measured retained fibre detail before publication."""
from pathlib import Path
from PIL import Image
import numpy as np,json,sys,re,struct,gzip
a=Path(sys.argv[1])/'Resources/ApartmentArt';cat=json.loads((a/'CurtainPalette.txt').read_text());ch=cat['choices']
assert [c['id'] for c in ch]==['original','warm-white','linen-grey','midnight','graphite','matte-black']
def lin(v):return np.where(v<=.04045,v/12.92,((v+.055)/1.055)**2.4)
def enc(v):return np.where(v<=.0031308,12.92*v,1.055*v**(1/2.4)-.055)
def hexcol(h):return np.frombuffer(bytes.fromhex(h[1:]),dtype='B')/255
def im(k):
 file=a/(k+'.jpg');pic=Image.open(file);assert pic.mode=='RGB';return np.asarray(pic)/255
base=im('Linen_Color');neutral=im(cat['map']);assert base.shape==neutral.shape
corr=np.corrcoef(base[:,:,1].ravel(),neutral[:,:,1].ravel())[0,1]
assert corr>.97 and np.mean(np.all(neutral==1,axis=-1))<.001,corr
for i,c in enumerate(ch):
 tex=neutral if i else base;t=hexcol(c['tint'] if i else '#EEEBE3')
 med=enc(lin(np.median(tex.reshape(-1,3),0))*lin(t))
 assert np.max(abs(med-hexcol(c['swatch'])))<.009,(c,med)
m=(a/'Materials/Linen.mat').read_text();assert '_SurfaceType: 0' in m and 'm_CustomRenderQueue: 2225' in m
for fn in ['Linen_Normal.jpg','Linen_Mask.png']:
 guid=re.search(r'^guid: (\w+)$',(a/(fn+'.meta')).read_text(),re.M)[1];assert guid in m
raw=gzip.decompress((a/'Blackout.bytes').read_bytes());assert raw[:8]==b'APT1'+struct.pack('<I',1) and raw[8:14]==b'\x05Linen'
print(f'PASS: six opaque curtain finishes; retained measured yarn pattern r={corr:.5f}; actual surface groups/normals/masks and measured neutral-light swatches verified.')
