"""Optional recreation of the scanned paper and handwriting; not executed in-game."""
from pathlib import Path
from PIL import Image
import os,json,hashlib,urllib.request
root=Path(__file__).resolve().parents[1];cache=Path(os.environ['STL_ASSET_CACHE']).resolve();d=cache/'unpacked/office-notepads'
src=json.loads((root/'SOURCE_STATIONERY.json').read_text())
def get(url,sha,target):
 target.parent.mkdir(exist_ok=True,parents=True)
 v=target.read_bytes() if target.exists() else urllib.request.urlopen(url,timeout=60).read()
 if hashlib.sha256(v).hexdigest()!=sha:raise ValueError('Source archive changed: '+url)
 target.write_bytes(v)
for item in src['model']['inputs']:
 rel=item['role'];get(item['source'],item['sha256'], d/('raw.gltf' if rel=='gltf' else rel))
for i,im in enumerate(json.loads((d/'raw.gltf').read_text())['images']):
 Image.open(d/im['uri']).convert('RGB').save(d/('t%d.png'%i))
f=src['handwriting'];get(f['source'],f['sha256'],cache/'Caveat.ttf')
