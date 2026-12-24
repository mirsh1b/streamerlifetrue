"""Offline structural acceptance for device assets, not a Unity Player render."""
from pathlib import Path
import json, math
from check_native_sources import mesh
root=Path(__file__).resolve().parents[1]
gear=root/'Resources/Workstation/Gear'
def run():
    sources=json.loads((root/'SOURCE_GEAR.json').read_text())
    target={x for row in sources for x in row['outputs']}
    assert len(sources)==6 and target | {'SceneController'}=={p.stem for p in gear.glob('*.stmesh')}
    assert all(x['license']=='CC0-1.0' and len(x['sha256'])==64 and x['url'].startswith('https://') for x in sources)
    total=0
    for p in sorted(gear.glob('*.stmesh')):
        geom=mesh(p);total+=geom['triangles']
        low,high=geom['bounds']
        assert geom['degenerate_after_quantization']==0 and geom['triangles']>(500 if p.stem=='SceneController' else 1000), p
        if p.stem.startswith('Camera'): assert 0.06<high[1]-low[1]<0.11, p
        if p.stem.startswith('Pc'): assert 0.44<high[1]-low[1]<0.49 and abs(low[1])<1e-5,p
        for slot in geom['materials']:
            s=json.loads((root/'Surfaces'/(slot+'.stmat')).read_text())
            for key in ('albedo','normal','mask'):
                if s[key]: assert (root/'Surfaces'/s[key]).is_file(), (slot,key)
    fans=json.loads((gear/'Fans.json').read_text())
    assert {k:len(v) for k,v in fans.items()}=={'flagship':7,'performance':3}
    for poses in fans.values():
        for pose in poses:
            assert all(len(pose[k])==3 and all(math.isfinite(x) for x in pose[k]) for k in ('p','r','s'))
            assert all(s>0 for s in pose['s'])
    print(f"{len(target)+1} equipment meshes (including original scene console), {total:,} source triangles, six CC0 source records; three cameras, three cases, ten fan poses. No native render asserted.")
if __name__=='__main__': run()
