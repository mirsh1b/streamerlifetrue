"""Cook actual licensed PC/camera assemblies with original PBR maps and physical dimensions."""
import json,numpy as np
from scipy.spatial.transform import Rotation
import buildset as b
from bake import parts
from gear_surfaces import surface,material,model,transform,bounds
G=b.ROOT/'Resources/Workstation/Gear';G.mkdir(parents=True,exist_ok=True);b.RES=G

def align_pc(items,targetHeight):
 lo,hi=bounds(items);sy=targetHeight/(hi[1]-lo[1]);out=[]
 for m,data in items:
  # Source right-side window must face the seated player to the left of the tower.
  out.append((m,transform(data,(1,sy,1),(-(hi[0]+lo[0])*.5,-lo[1]*sy,.221-hi[2]),mirror=True)))
 return out

creator=model('desktop-pc','darkcase');items=[]
for node,mat,data in creator:
 if node=='desktop-pc_window_glass':
  # Keep the actual case panel; remove the flat illustrative fan/GPU/RAM overlays.
  if 'glass_window' not in b.source('desktop-pc').d['materials'][int(mat.rsplit('_',1)[1])].get('name',''):continue
  mat=surface('GearCreatorWindow',[.025,.03,.038,1],.12,.62)
 if node=='desktop-pc_glow_rings':
  v,n,uv,t=data;keep=(v[t][:,:,2].mean(1)<-.17);t=t[keep]
  if len(t)==0:continue
  vs,idx=np.unique(t.reshape(-1),return_inverse=True);data=(v[vs],n[vs],uv[vs],idx.reshape(-1,3))
 items.append((mat,data))
b.write('PcCreator',align_pc(items,.450))
# Flagship actual fish-tank build. All original motherboard/GPU, tubing, fans and solid glass borders.
glass=model('pc-glass','neutral');base=[];rotors=[]
for node,mat,data in glass:
 if '_rotor'in node:rotors.append((node,mat,data))
 else:base.append((mat,data))
sample=[(m,d)for node,m,d in rotors if node=='gaming-pc_fan_4_rotor']
lo,hi=bounds(sample);shaft=(lo+hi)*.5
b.write('FanRotor',[(m,transform(d,move=-shaft))for m,d in sample])
flagbody=align_pc(base,.480);b.write('PcFlagship',flagbody)
lo,hi=bounds(base);sf=.480/(hi[1]-lo[1])
fanrows=[]
for node in sorted(set(k for k,m,d in rotors)):
 group=[(m,d)for k,m,d in rotors if k==node];a,z=bounds(group);c=(a+z)*.5
 c=np.array([-c[0],c[1]*sf,.221-hi[2]+c[2]])
 fanrows.append(dict(p=c.tolist(),r=[90,0,0] if node.endswith('_7_rotor') else [0,0,0],s=[1,sf,1]))
# Performance: actual different ventilated shell, with genuine motherboard, memory, GPU, cooler
# and fan assemblies extracted from source fish-tank geometry and fitted within its smaller chassis.
performance=[(m,d)for _,m,d in model('pc-case','darkcase')]
source=b.source('pc-glass');bodymat=material('pc-glass',0,'neutral')
for node,mi,v,n,uv,t in parts(source):
 if node!='gaming-pc_body':continue
 a=v.min(0);z=v.max(0)
 if a[1]>=.119 and z[1]<=.473 and a[2]>-.230 and z[2]<.230 and a[0]>-.116 and z[0]<.110:
  performance.append((bodymat,transform((v,n,uv,t),(.86,.88,.90),(-.004,.018,0))))
housing=None
for i,(node,mi,v,n,uv,t) in enumerate(parts(source)):
 if i==267 and node=='gaming-pc_body':
  cc=(v.min(0)+v.max(0))*.5;housing=(v-cc,n,uv,t);break
assert housing is not None
r=Rotation.from_euler('x',90,degrees=True).as_matrix();perfrot=[]
for y in (.145,.261,.377):
 pos=np.array([.019,y,-.211]);performance.append((bodymat,transform(housing,(.93,.93,.93),pos,rotation=r)))
 perfrot.append(dict(p=[-pos[0],float(pos[1]),float(pos[2]+.221-.23555)],r=[90,0,0],s=[.93,.93,.93]))
b.write('PcPerformance',align_pc(performance,.480))
# Monitor-clipped budget camera, actual separate lens/glass, actual clip/cable from CC0 source.
hcam=model('webcam','dark');b.write('CameraHd',[(m,transform(d))for _,m,d in hcam])
# Higher-tier complete source quality inspected prior to import: neutral metal housing, larger lens and mount.
mcam=model('mint-webcam','silver');lo,hi=bounds([(m,d)for _,m,d in mcam]);target=np.array([.112,.084,.049]);f=target/(hi-lo);shift=np.array([-(hi[0]+lo[0])*.5*f[0],-lo[1]*f[1],-(hi[2]+lo[2])*.5*f[2]])
b.write('Camera4K',[(m,transform(d,f,shift))for _,m,d in mcam])
# Original procedural interchangeable-lens model, dark recolor rather than the source candy finish.
cine=model('camera','darkcamera');b.write('CameraCinema',[(m,transform(d,(.86,.86,.86)))for _,m,d in cine])
(G/'Fans.json').write_text(json.dumps({'flagship':fanrows,'performance':perfrot},separators=(',',':'))+'\n')
