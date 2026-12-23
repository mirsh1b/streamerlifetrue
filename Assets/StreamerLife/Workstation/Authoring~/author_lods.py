"""Cook actual alternate artist-authored representations. Preserve high materials after checking atlas compatibility."""
from pathlib import Path
import numpy as np,json
from PIL import Image
import buildset as b
outputs=b.ROOT/'Resources/WorkstationLod';outputs.mkdir(exist_ok=True);b.RES=outputs
counts={}
for slug,outname in [('office-chair','Chair'),('mechanical-keyboard','Keyboard'),('gaming-mouse','Mouse'),('over-ear-headphones','Headphones')]:
 high=b.source(slug);low=b.source(slug+'-l1')
 assert len(high.d['materials'])==len(low.d['materials']),slug
 for i in range(len(high.d['images'])):
  x=np.array(Image.open(high.path/('t%d.png'%i)).convert('RGB').resize((128,128),Image.Resampling.BOX),float)
  y=np.array(Image.open(low.path/('t%d.png'%i)).convert('RGB').resize((128,128),Image.Resampling.BOX),float)
  psnr=-10*np.log10(max(1e-10,np.mean(((x-y)/255)**2)));assert psnr>40,(slug,i,psnr)
 groups=[];nt=0
 for n,mi,v,norm,uv,t in low.parts:
  if slug=='over-ear-headphones' and n=='cable':continue
  if slug=='gaming-mouse' and n=='mouse_pad':continue
  if slug=='office-chair':v,norm=b.tr(yaw=180)(0,v,norm)
  assert len(v)<=65535
  groups.append((b.matname(slug,mi),(v,norm,uv,t)));nt+=len(t)
 b.write(outname,groups);counts[outname]=nt
print('Author LOD triangles',counts)
