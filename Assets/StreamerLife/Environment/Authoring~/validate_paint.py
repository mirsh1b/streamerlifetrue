"""Verify actual paintable mesh subgroups and measured palette response with original plaster."""
from pathlib import Path
import gzip,struct,sys,json
import numpy as np
from PIL import Image
a=Path(sys.argv[1])/'Resources/ApartmentArt'
p=json.loads((a/'WallPaintPalette.txt').read_text())['choices'];ids=['original','warm-white','stone-grey','sage','slate-blue','matte-charcoal']
assert [x['id'] for x in p]==ids and len(set(x['label'] for x in p))==6 and p[0]['tint']==''
def linear(v):return np.where(v<=.04045,v/12.92,((v+.055)/1.055)**2.4)
def lamp_luminance(rgb):return float(np.dot(rgb,[.2126,.7152,.0722]))
sample=np.median(np.asarray(Image.open(a/'Plaster_Color.jpg')).reshape(-1,3),axis=0)/255
base=linear(sample);cols=[]
for paint in p[1:]:
 tint=linear(np.array(tuple(bytes.fromhex(paint['tint'][1:])))/255)
 col=base*tint;cols.append(col)
assert all(.01<lamp_luminance(c)<.88 for c in cols)
assert .025<lamp_luminance(cols[4])<.075, ('matte black must not crush to unlit zero',cols[-1])
assert all(np.linalg.norm(c-d)>.05 for n,c in enumerate(cols) for d in cols[:n])
# Physical resources must contain named wall-only submeshes in Shell; ceiling/wood trim remain independent.
b=gzip.decompress((a/'Shell.bytes').read_bytes());n=struct.unpack_from('<I',b,4)[0];o=8;groups=[]
for _ in range(n):
 l=b[o];o+=1;groups.append(b[o:o+l].decode());o+=l;nv,ni=struct.unpack_from('<II',b,o);o+=8+nv*32+ni*4
assert set(groups)=={'Accent','Plaster','OakFloor','Ceiling','Trim'} and o==len(b)
print('PASS: 6 unique room finishes; actual wall classes only:',groups)
print('Warm white, grey, sage, blue, charcoal linear luminance on representative actual plaster:',[round(lamp_luminance(c),3) for c in cols])
