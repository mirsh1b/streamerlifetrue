"""Ray-test the actual shipped cloth endpoints for holes. No Unity or offscreen mock scene."""
import gzip,struct,sys,pathlib,numpy as np
p=pathlib.Path(sys.argv[1])/'Resources/ApartmentArt/Blackout.bytes';raw=gzip.decompress(p.read_bytes());n=struct.unpack_from('<i',raw,4)[0];ofs=8;all_tri=[]
for i in range(n):
 l=raw[ofs];ofs+=1+l;nv,ni=struct.unpack_from('<ii',raw,ofs);ofs+=8;v=np.frombuffer(raw,'<f4',nv*8,ofs).reshape(-1,8)[:,:3].astype('float64');ofs+=nv*32
 ix=np.frombuffer(raw,'<i4',ni,ofs).reshape(-1,3);ofs+=ni*4;all_tri.append(v[ix])
tri=np.concatenate(all_tri);a=tri[:,0];e1=tri[:,1]-a;e2=tri[:,2]-a;c=0
for origin in [(-1.1,1.65,-2.05),(.65,1.20,1),(-1.36,1.21,.2),(1.60,1.65,-1.62),(-.78,1.60,2.20)]:
 orig=np.asarray(origin);s=orig-a;q=np.cross(s,e1);tq=(e2*q).sum(1)
 for zz in np.linspace(.59,2.41,11):
  for yy in np.linspace(.982,2.288,9):
   d=np.array([2.44,yy,zz])-orig;h=np.cross(d,e2);det=(e1*h).sum(1)
   ok=np.abs(det)>1e-10;inv=np.zeros_like(det);np.divide(1,det,out=inv,where=ok);u=(s*h).sum(1)*inv;v=q@d*inv;t=tq*inv
   if not np.any(ok&(u>=-1e-6)&(v>=-1e-6)&(u+v<=1.00001)&(t>0)&(t<1)):raise AssertionError(('visible through blackout',origin,zz,yy))
   c+=1
print(f'PASS: {c} actual mesh rays from entry, seat, sofa, kitchen approach and corner intersect opaque studio blackout before reaching glass.')
