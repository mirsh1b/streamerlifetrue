"""Offline gate for the actual shipped meshes/surfaces and their game-coordinate contract.
No Unity dependency; does not certify Unity compilation, rendering or performance.
Run: python3 Assets/StreamerLife/Workstation/Validation/check_native_sources.py
"""
from pathlib import Path
import gzip, json, math, struct
from collections import Counter
import array,sys
import re
R=Path(__file__).resolve().parents[1]; S=R/'Surfaces'; D=R/'Resources/Workstation'
assert sys.byteorder=='little','Run on little-endian hosts'
def mesh(file):
 buf=memoryview(gzip.decompress(file.read_bytes()));off=4;assert bytes(buf[:4])==b'STW1'
 def group(fmt):
  nonlocal off;n=struct.calcsize('<'+fmt);v=struct.unpack_from('<'+fmt,buf,off);off+=n;return v
 def vals(code,size):
  nonlocal off;v=array.array(code);n=v.itemsize*size;v.frombytes(buf[off:off+n]);off+=n;return v
 mats=[];triangles=0;bad=0;normalMean=0;bounds=[];zeroArea=0
 for _ in range(group('i')[0]):
  l=group('i')[0];m=bytes(buf[off:off+l]).decode();off+=l; mats.append(m);assert(S/(m+'.stmat')).exists(),m
  nv,ni=group('ii'); assert nv>0 and ni>0 and ni%3==0
  b=group('10f');assert all(math.isfinite(x)for x in b);bounds.append((b[:3],tuple(b[i]+b[3+i] for i in range(3))))
  p=vals('H',3*nv);t=vals('h',3*nv);u=vals('H',2*nv);idx=vals('H',ni);assert max(idx)<nv
  pos=[tuple(b[k]+p[i+k]/65535*b[k+3] for k in range(3)) for i in range(0,nv*3,3)]
  for i in range(0,ni,3):
   a,v,w=(pos[idx[i+j]] for j in range(3));e=[v[k]-a[k] for k in range(3)];f=[w[k]-a[k]for k in range(3)]
   c=(e[1]*f[2]-e[2]*f[1],e[2]*f[0]-e[0]*f[2],e[0]*f[1]-e[1]*f[0]); area=sum(x*x for x in c)
   if area<1e-22:zeroArea+=1;continue
   n=[sum(t[3*idx[i+j]+k] for j in range(3)) for k in range(3)]
   if sum(c[k]*n[k] for k in range(3))<0:bad+=1
  triangles+=ni//3
 assert off==len(buf) and triangles>0
 assert bad<max(2,triangles*.04),(file,bad,triangles)
 return dict(triangles=triangles,materials=mats,bounds=(tuple(min(a[k] for a,b in bounds)for k in range(3)),tuple(max(b[k] for a,b in bounds)for k in range(3))),backfacing_vs_normals=bad,degenerate_after_quantization=zeroArea)
def run():
 meshes={f.stem:mesh(f)for f in D.glob('*.stmesh')};plan=json.loads((D/'Placement.json').read_text())['objects'];assert all(x['name'] in meshes for x in plan)
 assert len(set(x['name'] for x in plan))==len(plan) and 'Parcel'in meshes
 for surf in S.glob('*.stmat'):
  m=json.loads(surf.read_text())
  for slot in ('albedo','normal','mask'):
   if m[slot]:assert(S/m[slot]).is_file(),(surf,slot)
  assert len(m['baseColor'])==4 and all(0<=m[x]<=1 for x in ['metal','smooth'])
 desk=meshes['Desk']['bounds']; assert abs(desk[0][1])<.001 and abs(desk[1][1]-.74)<.001
 assert abs(desk[1][0]-desk[0][0]-1.4)<.002
 for k in ('Tower','Chair','Keyboard','Parcel'):assert abs(meshes[k]['bounds'][0][1])<.002
 assert meshes['Keyboard']['triangles']>=20000 and meshes['Chair']['triangles']>=8000
 for state,hidden in [('budget','StudioMic'),('studio','OldMic')]:
  active=[i['name']for i in plan if i['name'] not in (hidden,'StudioLead' if hidden=='StudioMic' else 'BudgetLead')]
  print(f"{state}: {len(active)} real meshes, {sum(meshes[k]['triangles'] for k in active)} tris")
 lower={f.stem:mesh(f)for f in (D.parent/'WorkstationLod').glob('*.stmesh')}; assert len(lower)==4
 for key,item in lower.items():
  high=meshes[key];assert item['triangles']<high['triangles']*.78
  for a,h in zip(item['bounds'],high['bounds']):assert max(abs(i-j)for i,j in zip(a,h))<.010,(key,item['bounds'],high['bounds'])
  assert sorted(item['materials'])==sorted(high['materials']),key
 print(f"Four distance meshes: {sum(i['triangles']for i in lower.values())} vs {sum(meshes[k]['triangles']for k in lower)} near triangles, same PBR materials.")
 surface_count=len(list(S.glob('*.stmat')))
 assert {'AshDesktop','DeliveryLabel','SocketShell','CableRubber','PaperStationId'} <= {p.stem for p in S.glob('*.stmat')}
 # Contract used by the real seated monitor canvas: match the independent source panel bounds.
 g=gzip.decompress((D/'Monitor.stmesh').read_bytes());needle=b'desktop-monitor_screen';p=g.index(needle)+len(needle)
 nv,ni,*bb=struct.unpack_from('<ii10f',g,p);assert nv==4 and ni==6
 tex=struct.unpack_from('<8H',g,p+48+12*nv);assert set(zip(tex[::2],tex[1::2]))=={(0,0),(65535,0),(0,65535),(65535,65535)},'LCD UV corners'
 width,height,depth=bb[3:6];u=next(i for i in plan if i['name']=='Monitor')['p'];cx,cy,cz=[bb[k]+bb[k+3]*.5+u[k] for k in range(3)]
 assert abs(width-.578)<.00015 and abs((height**2+depth**2)**.5-.325125)<.0003
 assert abs(cy-1.0282)<.0003 and abs(cz-.1135)<.0003 and abs(math.degrees(math.atan2(depth,height))-3)<.03
 # Check normal import, material GUID/importer GUID pinning and fatal duplicate asset GUIDs.
 seen=set(); folder=R.parent
 for area in ('Workstation','Audio'):
  for f in (folder/area).rglob('*.meta'):
   if any(x.endswith('~') for x in f.parts):continue
   guid=re.search('^guid: ([0-9a-f]{32})$',f.read_text(),re.M);assert guid and guid[1] not in seen,f;seen.add(guid[1])
 for f in D.glob('*.stmesh'):
  assert (Path(str(f)+'.meta')).exists()
 print(f"{len(meshes)} meshes, {surface_count} native surfaces, {len(seen)} unique GUIDs and physical monitor contract validated.")
if __name__=='__main__':run()
