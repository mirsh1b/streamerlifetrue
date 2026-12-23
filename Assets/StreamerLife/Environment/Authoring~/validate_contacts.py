"""Use actual packed triangles to check support contacts, not object pivots or visual guesses."""
import struct,gzip,sys,pathlib,numpy as np
root=pathlib.Path(sys.argv[1])/'Resources/ApartmentArt'
def batch(zone,material):
 b=gzip.decompress((root/(zone+'.bytes')).read_bytes());i=8
 for _ in range(struct.unpack_from('<I',b,4)[0]):
  n=b[i];key=b[i+1:i+1+n].decode();i+=1+n;nv,ni=struct.unpack_from('<II',b,i);i+=8
  v=np.frombuffer(b,'<f4',nv*8,i).reshape(-1,8)[:,:3].astype(float);i+=nv*32
  idx=np.frombuffer(b,'<i4',ni,i).reshape(-1,3);i+=ni*4
  if key==material:return v,v[idx]
 raise ValueError((zone,material))
def verify(obj,surface,min_gap,max_gap):
 v,_=batch(*obj);lowest=v[v[:,1]<v[:,1].min()+.00045]
 points=np.unique(np.round(lowest,5),axis=0);_,t=batch(*surface)
 a=t[:,0,:];e1=t[:,1,:]-a;e2=t[:,2,:]-a
 cross=np.cross(e2,e1);mask=(np.abs(cross[:,1])>1e-10)
 # Only consider upward-facing support, not furniture backs or bottom faces.
 mask&=((-cross[:,1])>1e-9)
 a=a[mask];e1=e1[mask];e2=e2[mask];det=e1[:,0]*e2[:,2]-e1[:,2]*e2[:,0]
 out=[]
 for p in points:
  sx=p[0]-a[:,0];sz=p[2]-a[:,2]
  u=(sx*e2[:,2]-sz*e2[:,0])/det;w=(e1[:,0]*sz-e1[:,2]*sx)/det
  valid=(u>=-.00001)&(w>=-.00001)&(u+w<=1.00001)
  y=a[:,1]+u*e1[:,1]+w*e2[:,1]
  valid&=(y<=p[1]-min_gap+1e-5)&(y>=p[1]-max_gap-1e-5)
  if not valid.any():raise AssertionError((obj,surface,p,'unsupported'))
  out.append(p[1]-y[valid].max())
 print('%s/%s supported on %s/%s: %d unique measured bottoms, %.2f…%.2fmm'%(*obj,*surface,len(out),min(out)*1000,max(out)*1000))
verify(('Sofa','SofaFeet'),('Living','Rug'),-.001,.002)
verify(('Cabinet','Basket'),('Cabinet','Console'),-.001,.004)
verify(('ShelfPlant','Plant'),('Living','Wood'),-.001,.002)
verify(('Kitchen','Bowl'),('Kitchen','Counter'),-.001,.0035)
verify(('Cooking','Kettle'),('Kitchen','Counter'),-.001,.0025)
