"""Measure the overlap between the FINAL packed left and right blackout panels (in actual metres).
Coverage alone cannot detect two opaque panels intersecting each other. Classify faces using the
signed fabric U progression along the window; ignore returns/pelmet and horizontal closure caps.
Find front and back faces at identical physical y/z coordinates using actual triangle interpolation."""
import gzip,struct,sys
from pathlib import Path
import numpy as np
root=Path(sys.argv[1])/'Resources/ApartmentArt'
b=gzip.decompress((root/'Blackout.bytes').read_bytes());i=8
parts={-1:[],1:[]}
for n in range(struct.unpack_from('<I',b,4)[0]):
    k=b[i];key=b[i+1:i+1+k].decode('ascii');i+=1+k
    nv,ni=struct.unpack_from('<II',b,i);i+=8
    v=np.frombuffer(b,'<f4',nv*8,i).reshape(-1,8).astype(float);i+=nv*32
    ix=np.frombuffer(b,'<i4',ni,i).reshape(-1,3);i+=ni*4
    if key!='Linen':continue
    tmp=v[ix];uv=tmp[:,:,6];pos=tmp[:,:,:3];z=pos[:,:,2]
    dx=(uv-uv.mean(axis=1,keepdims=True));dz=z-z.mean(axis=1,keepdims=True)
    ud=dx.std(axis=1);slope=(dx*dz).sum(axis=1)/np.maximum(1e-14,(dx*dx).sum(axis=1))
    candidates=(ud>.00001)&(abs(slope)>.19)&(abs(slope)<.24)&(z.min(1)<1.569)&(z.max(1)>1.431)
    for sign in (-1,1):
        vv=pos[candidates&(sign*slope>0)]
        if len(vv):parts[sign].append(vv)
def prep(parts):
    ts=np.concatenate(parts);a=ts[:,0];s=ts[:,1]-a;e=ts[:,2]-a
    det=s[:,1]*e[:,2]-s[:,2]*e[:,1];good=abs(det)>1e-11
    return a[good],s[good],e[good],det[good]
def hits(p,y,z):
    a,e,f,det=p;dy=y-a[:,1];dz=z-a[:,2]
    u=(dy*f[:,2]-dz*f[:,1])/det;v=(dz*e[:,1]-dy*e[:,2])/det
    inside=(u>=-1e-8)&(v>=-1e-8)&(u+v<=1.00000001)
    return (a[:,0]+u*e[:,0]+v*f[:,0])[inside]
left,right=prep(parts[1]),prep(parts[-1]);gaps=[]
for y in np.linspace(.075,2.50,39):
    for z in np.linspace(1.433,1.565,83):
        l,r=hits(left,y,z),hits(right,y,z)
        if len(l)<2 or len(r)<2:raise AssertionError(('missing front/back panel overlap',y,z,len(l),len(r)))
        gaps.append(r.min()-l.max())
gaps=np.array(gaps)
print('Final packed overlap at %d physical rays: signed back-to-front gap %.2f…%.2f mm; intersecting sample rays %d.'%(len(gaps),1000*gaps.min(),1000*gaps.max(),(gaps<=0).sum()))
if gaps.min()<.002 or gaps.max()>.050:raise AssertionError('Intersecting fabric or an oversized seam gap')
