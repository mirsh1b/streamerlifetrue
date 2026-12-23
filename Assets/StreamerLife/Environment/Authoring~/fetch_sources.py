"""Optional build-time asset cache. A player or a Unity import never needs a network request."""
import argparse,hashlib,json,pathlib,shutil,tempfile,urllib.parse,urllib.request
ap=argparse.ArgumentParser(description=__doc__);ap.add_argument('cache',type=pathlib.Path);ap.add_argument('--verify-only',action='store_true');args=ap.parse_args()
root=args.cache.resolve();rows=json.loads(pathlib.Path(__file__).with_name('source-manifest.json').read_text())['sources']
def verified(path,row):
 if not path.is_file() or path.stat().st_size!=row['bytes']:return False
 with path.open('rb') as f:
  h=hashlib.sha256()
  while block:=f.read(262144):h.update(block)
  return h.hexdigest()==row['sha256']
for row in rows:
 dest=(root/row['file']).resolve()
 if root not in dest.parents:raise ValueError('Asset path outside cache')
 if verified(dest,row):continue
 if args.verify_only:raise ValueError('Missing or changed cache file: '+row['file'])
 url=urllib.parse.urlsplit(row['url'])
 if url.scheme!='https' or url.hostname not in {'dl.polyhaven.org','raw.githubusercontent.com'}:raise ValueError('Unexpected asset origin')
 dest.parent.mkdir(parents=True,exist_ok=True)
 with tempfile.NamedTemporaryFile(dir=dest.parent,delete=False) as t:
  tmp=pathlib.Path(t.name)
  try:
   with urllib.request.urlopen(row['url'],timeout=60) as source:shutil.copyfileobj(source,t,262144)
   t.flush()
   if not verified(tmp,row):raise ValueError('Downloaded file failed validation: '+row['file'])
   t.close();tmp.replace(dest)
  finally:tmp.unlink(missing_ok=True)
print('Verified',len(rows),'source files;',sum(r['bytes'] for r in rows),'bytes. See ART-SOURCES.md for licenses.')
