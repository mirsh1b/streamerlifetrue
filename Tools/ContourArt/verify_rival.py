"""Inspect shipped arena geometry and the 17 shipped poses; no source GLB or service needed."""
import io,struct,hashlib,re
from pathlib import Path
import numpy as np
from PIL import Image
from scipy.spatial.transform import Rotation as Rot
root=Path(__file__).resolve().parents[2]/'Assets/StreamerLife/Computer/Resources/Volna'
def load():
    b=io.BytesIO((root/'RivalAthlete.bytes').read_bytes());assert b.read(8)==b'STAC2\r\n\0';nb,nl=struct.unpack('<HH',b.read(4));assert (nb,nl)==(24,2)
    names=[];parents=[];rest=[]
    for j in range(nb):
        names.append(b.read(b.read(1)[0]).decode());pa,*pos=struct.unpack('<h3f',b.read(14));assert pa<j;parents.append(pa);rest.append(pos)
    parts=[]
    for want in [4900,1340]:
        n,ni,w,h,l=struct.unpack('<IIHHI',b.read(16));assert ni==want*3 and w==h==1
        dt=np.dtype([('pos','<f4',3),('norm','<i2',3),('uv','<u2',2),('j','u1',4),('w','u1',4)])
        v=np.frombuffer(b.read(30*n),dt);ix=np.frombuffer(b.read(ni*2),'<u2').reshape(-1,3)
        assert ix.max()<n and v['j'].max()<nb and np.all(v['w'].sum(1)==255)
        assert Image.open(io.BytesIO(b.read(l))).size==(1,1);parts.append((v,ix))
    assert not b.read()
    f=io.BytesIO((root/'RivalWalk.bytes').read_bytes());assert f.read(4)==b'RWK2' and struct.unpack('<HH',f.read(4))==(24,17)
    frames=[]
    for i in range(17):
        y=struct.unpack('<f',f.read(4))[0];q=np.frombuffer(f.read(nb*8),'<i2').reshape(nb,4).astype(float)/32767.
        assert np.max(abs(np.linalg.norm(q,axis=1)-1))<.001;frames.append((y,q))
    grid=np.frombuffer(f.read(640),'<i2').reshape(64,5)/10000.;assert not f.read();return names,np.array(parents),np.array(rest),parts,frames,grid
def skin(parents,rest,v,q,lift):
    w=[];p=[];d=Rot.from_quat(q).as_matrix()
    for j,k in enumerate(parents):
        w.append(d[j] if k<0 else w[k]@d[j]);p.append(rest[j] if k<0 else p[k]+w[k]@(rest[j]-rest[k]))
    w,p=np.array(w),np.array(p);bones=v['j'];wt=v['w']/255.
    sk=np.sum((np.einsum('nwij,nwj->nwi',w[bones],v['pos'][:,None,:]-rest[bones])+p[bones])*wt[:,:,None],axis=1);sk[:,1]+=lift
    norm=np.sum(np.einsum('nwij,nj->nwi',w[bones],v['norm']/32767.)*wt[:,:,None],axis=1);norm/=np.maximum(np.linalg.norm(norm,axis=1)[:,None],1e-7)
    return sk,norm,p
def blend(a,b,t):
    l,q=a;m,r=b;dot=(q*r).sum(1);sg=np.where(dot<0,-1.,1.);r=r*sg[:,None];ang=np.arccos(np.clip(abs(dot),0.,1.));sm=ang<.001
    div=np.maximum(np.sin(ang),1e-9);wa=np.where(sm,1-t,np.sin((1-t)*ang)/div);wb=np.where(sm,t,np.sin(t*ang)/div)
    return l+(m-l)*t,q*wa[:,None]+r*wb[:,None]
if __name__=='__main__':
    names,parents,rest,parts,frames,grid=load();assert len(set(names))==24 and names[0]=='Hips'
    feet=[];height=[];strides=[];check=0
    for level,(v,ix) in enumerate(parts):
        strides2=[]
        for j in range(16):
            for t in [0.,.33,.67]:
                a=frames[j+1];b=frames[(j+1)%16+1]
                for moving in [0.,.16,.5,.78,1.]:
                    _,q=blend(frames[0],blend(a,b,t),moving);at=(j+t)*4;row=int(at)%64;at-=int(at);m=moving*4;col=min(3,int(m));m-=col
                    l=(1-at)*grid[row]+at*grid[(row+1)%64];y=l[col]*(1-m)+l[col+1]*m;xyz,n,p=skin(parents,rest,v,q,y)
                    feet.append(xyz[:,1].min());height.append(xyz[:,1].max());strides2.append(p[names.index('LeftFoot'),2]-p[names.index('RightFoot'),2]);assert np.isfinite(n).all();check+=1
        strides.append(np.ptp(strides2));assert strides[-1]>.65
    for k,dim,srgb in [('Color',768,1),('Normal',512,0),('Mask',256,0)]:
        ext='png' if k=='Mask' else 'jpg';p=root/('RivalClub_'+k+'.'+ext);assert Image.open(p).size==(dim,dim);s=(p.with_name(p.name+'.meta')).read_text()
        assert 'sRGBTexture: '+str(srgb) in s and re.search(r'guid: (\w+)',s)[1] in (root/'RivalClub.mat').read_text()
    print('Rival skin ground range',min(feet),max(feet),'heights',min(height),max(height),'stride ranges',strides)
    assert min(feet)>-.012 and max(feet)<.013 and min(height)>1.51 and max(height)<1.86
    print('PASS: two LOD skins, %d poses/interpolations, physical foot, correct HDRP map channels and material links.'%check)
