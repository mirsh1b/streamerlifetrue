"""Check actual shipped floor images, grain alignment and isolated floor/ceiling/wall targets."""
from pathlib import Path
import numpy as np,sys,json,struct,gzip,re
from PIL import Image
a=Path(sys.argv[1])/'Resources/ApartmentArt';p=json.loads((a/'SurfaceFinishPalette.txt').read_text())
assert [r['id'] for r in p['floor']]==['natural','washed','honey','smoked','walnut','charcoal']
assert [r['id'] for r in p['ceiling']]==['original','white','ivory','light-grey','blue-grey','graphite']
def linear(v):return np.where(v<.04045,v/12.92,((v+.055)/1.055)**2.4)
def channels(img):
 b=np.asarray(Image.open(img).convert('RGB')).astype('float32')/255
 return b,linear(b)@np.asarray([.2126,.7152,.0722],dtype='float32')
original,Y=channels(a/'OakFloor_Color.jpg');medians=[];correlations=[]
for i,row in enumerate(p['floor']):
 name='OakFloor_Color' if not i else row['map'];f=a/(name+'.jpg')
 shade,L=channels(f);assert shade.shape==original.shape==(1024,1024,3)
 assert 'sRGBTexture: 1' in Path(str(f)+'.meta').read_text()
 rgb=np.median(shade.reshape(-1,3),axis=0)*255
 expected=np.frombuffer(bytes.fromhex(row['albedo'][1:]),dtype='B')
 assert np.max(abs(rgb-expected))<=2.1,(name,rgb,expected)
 corr=float(np.corrcoef(np.log(np.maximum(Y[::4,::4],.0001)).ravel(),np.log(np.maximum(L[::4,::4],.0001)).ravel())[0,1])
 assert corr>.987 and L.std()>.004,(name,'grain lost',corr,L.std())
 medians.append(rgb);correlations.append(corr)
assert all(np.linalg.norm(a-b)>19 for i,a in enumerate(medians) for b in medians[:i])
cc=np.array([np.frombuffer(bytes.fromhex(row['albedo'][1:]),dtype='B') for row in p['ceiling']]).astype(float);assert np.linalg.norm(cc[1]-cc[0])>10
albedo=linear(cc/255);assert np.min(albedo[-1])>.05 and np.max(albedo[-1])<.13
floor=(a/'Materials/OakFloor.mat').read_text();ceiling=(a/'Materials/Ceiling.mat').read_text()
guid=lambda x:re.search(r'^guid: (\w+)$',(a/(x+'.meta')).read_text(),re.M)[1]
for tex in ['OakFloor_Normal.jpg','OakFloor_Mask.png']:assert guid(tex) in floor,tex
assert guid('Plaster_Normal.jpg') in ceiling and '_NormalScale: 0.13' in ceiling
b=gzip.decompress((a/'Shell.bytes').read_bytes());o=8;groups=[]
for _ in range(struct.unpack_from('<I',b,4)[0]):
 n=b[o];groups.append(b[o+1:o+1+n].decode());o+=n+1;nv,ni=struct.unpack_from('<II',b,o);o+=8+nv*32+ni*4
assert set(groups)=={'Accent','Plaster','Trim','OakFloor','Ceiling'}
print('PASS: independent wall, floor and ceiling targets in shell; six floor + six ceiling modes,',len(medians)*len(cc),'independent surface combinations. Real log-grain correlation:',','.join(f'{v:.4f}' for v in correlations),'; existing floor normal and roughness preserved, fine ceiling plaster normal verified.')
