"""Optional artist-side retrieval. Never used by Unity, build or game."""
import hashlib,json,os,urllib.request
from pathlib import Path
root=Path(__file__).resolve().parents[1];dst=Path(os.environ['STL_ASSET_CACHE']).resolve();dst.mkdir(parents=True,exist_ok=True)
for record in json.loads((root/'SOURCE_MODELS.json').read_text())+json.loads((root/'SOURCE_MODEL_LODS.json').read_text()):
 target=dst/(record['asset']+'.glb')
 data=target.read_bytes() if target.exists() else urllib.request.urlopen(record['download'],timeout=60).read()
 if hashlib.sha256(data).hexdigest()!=record['sha256']:raise ValueError('Unexpected source data for '+record['asset'])
 target.write_bytes(data)

for surface in json.loads((root/'SOURCE_SURFACES.json').read_text()):
 for item in surface['inputs']:
  target=dst/('ash_'+item['role']+'.jpg')
  data=target.read_bytes() if target.exists() else urllib.request.urlopen(item['source'],timeout=60).read()
  if hashlib.sha256(data).hexdigest()!=item['sha256']:raise ValueError('Unexpected PBR map for '+item['role'])
  target.write_bytes(data)
