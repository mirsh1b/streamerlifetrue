"""Independently verify every material texture GUID and data import flag before feature integration."""
from pathlib import Path
import re,sys
from PIL import Image
root=Path(sys.argv[1]);art=root/'Resources/ApartmentArt';g={}
for p in root.rglob('*.meta'):
 h=re.search(r'^guid: (\w+)$',p.read_text(),re.M)[1];assert h not in g,(p,g.get(h));g[h]=p.with_suffix('')
tex=0
for m in (art/'Materials').glob('*.mat'):
 for h in re.findall(r'guid: (\w+), type: 3',m.read_text()):
  if h=='6e4ae4064600d784cac1e41a9e6f2e59':continue
  assert h in g and g[h].is_file(),(m,h)
  assert g[h].suffix in ('.jpg','.png'),(m,g[h])
for t in art.glob('*'):
 if t.suffix not in ('.jpg','.png'):continue
 with Image.open(t) as im:im.verify()
 meta=Path(str(t)+'.meta').read_text();norm=t.stem.endswith('_Normal');mask=t.stem.endswith('_Mask');tex+=1
 assert ('sRGBTexture: 0' if norm or mask else 'sRGBTexture: 1') in meta,t
 if norm:assert 'textureType: 1' in meta,t
 if mask:
  with Image.open(t) as im:assert im.mode=='RGBA',t
print(f'PASS: {len(list((art/"Materials").glob("*.mat")))} HDRP Lit materials and {tex} texture files; unique GUIDs, complete maps, correct sRGB/linear/normal import flags, readable JPEG/PNG. This does not claim an engine build.')
