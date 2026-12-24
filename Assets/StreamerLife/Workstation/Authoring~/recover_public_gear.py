"""Rebuild this optional CC0 asset set. No startup/build downloads. Takes ONLY six listed public inputs.
Usage: python recover_public_gear.py /path/to/cc0-cache [--fetch]
Install NumPy, SciPy and Pillow; in offline mode place publisher GLBs at the six specified filenames.
"""
import argparse, hashlib, io, json, os, re, struct, subprocess, sys, urllib.parse, urllib.request, uuid
from pathlib import Path
from PIL import Image
ROOT=Path(__file__).resolve().parents[1]
KEYS={'camera','webcam','mint-webcam','desktop-pc','pc-case','pc-glass'}
def main():
    a=argparse.ArgumentParser(description=__doc__);a.add_argument('cache',type=Path);a.add_argument('--fetch',action='store_true');args=a.parse_args()
    cache=args.cache.resolve();cache.mkdir(parents=True,exist_ok=True)
    manifest=json.loads((ROOT/'SOURCE_GEAR.json').read_text())
    assert len(manifest)==len(KEYS) and {row['asset'] for row in manifest}==KEYS
    for row in manifest:
        key=row['asset'];p=cache/(key+'.glb')
        if not p.exists():
            if not args.fetch:raise SystemExit(f"Missing {p.name}; download from {row['url']} or rerun --fetch")
            u=urllib.parse.urlsplit(row['download'])
            if row['license']!='CC0-1.0' or u.scheme!='https' or u.hostname not in ('mint.gg','grab3d.com'):raise ValueError('unapproved source')
            try:
                with urllib.request.urlopen(row['download'],timeout=90) as f:data=f.read(row['bytes']+1)
            except OSError as e:raise SystemExit(f"{p.name}: {e}; use publisher download at {row['url']}")
            if len(data)!=row['bytes'] or hashlib.sha256(data).hexdigest()!=row['sha256']:raise ValueError('Publisher file changed: '+key)
            p.write_bytes(data)
        if p.stat().st_size!=row['bytes']:raise ValueError('Unexpected source length: '+key)
        raw=p.read_bytes()
        if hashlib.sha256(raw).hexdigest()!=row['sha256']:raise ValueError('SHA mismatch: '+key)
        magic,vers,length,jl,jtype=struct.unpack_from('<4sIII4s',raw)
        if (magic,vers,length,jtype)!=(b'glTF',2,len(raw),b'JSON'):raise ValueError(key)
        doc=json.loads(raw[20:20+jl]);bl,bt=struct.unpack_from('<I4s',raw,20+jl);buf=raw[28+jl:]
        if bt!=b'BIN\0' or bl!=len(buf):raise ValueError(key)
        o=cache/'unpacked'/key;o.mkdir(parents=True,exist_ok=True)
        (o/'raw.gltf').write_text(json.dumps(doc));(o/'raw.bin').write_bytes(buf)
        for i,im in enumerate(doc.get('images',[])):
            bv=doc['bufferViews'][im['bufferView']];offset=bv.get('byteOffset',0);n=bv['byteLength']
            assert 0<=offset<=offset+n<=len(buf)
            with Image.open(io.BytesIO(buf[offset:offset+n])) as tex:tex.save(o/f't{i}.png')
        print('Verified',key,row['sha256'])
    env=os.environ.copy();env['STL_ASSET_CACHE']=str(cache);env['PYTHONDONTWRITEBYTECODE']='1'
    for script in ('cook_gear.py','cook_scene_switch.py'):
        subprocess.run([sys.executable,str(ROOT/'Authoring~'/script)],env=env,check=True)
    # Pin importer links and GUIDs exactly as in the recovered project; no anonymous editor-generated metadata.
    dest=ROOT/'Resources/Workstation/Gear'
    for p in [dest,*dest.iterdir(),*(ROOT/'Surfaces').glob('Gear*')]:
        if p.name.endswith('.meta'):continue
        if p.is_dir():src=ROOT/'Resources/Workstation/Mats'
        elif p.suffix=='.stmesh':src=ROOT/'Resources/Workstation/Monitor.stmesh'
        elif p.suffix=='.json':src=ROOT/'Resources/Workstation/Placement.json'
        elif p.suffix=='.stmat':src=ROOT/'Surfaces/CaseABS.stmat'
        elif p.name.endswith('_mask.png'):src=ROOT/'Surfaces/ash_veneer_mask.png'
        elif p.name.endswith('_normal.jpg'):src=ROOT/'Surfaces/ash_veneer_normal.jpg'
        elif p.name.endswith('_albedo.jpg'):src=ROOT/'Surfaces/ash_veneer_albedo.jpg'
        else:raise ValueError(p)
        key='Assets/StreamerLife/Workstation/'+p.relative_to(ROOT).as_posix()
        guid=uuid.uuid5(uuid.NAMESPACE_URL,'https://github.com/mirsh1b/streamerlifetrue/blob/main/'+key).hex
        text=Path(str(src)+'.meta').read_text()
        expected=re.sub(r'(?m)^guid: [a-f0-9]{32}$','guid: '+guid,text,count=1)
        dst=Path(str(p)+'.meta')
        if dst.exists() and dst.read_text()!=expected:raise ValueError('Existing asset has a different GUID or importer: '+key)
        dst.write_text(expected)
if __name__=='__main__':main()
