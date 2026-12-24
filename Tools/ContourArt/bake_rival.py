"""Build a small CC0 arena participant from two reduced STAC surfaces, the pinned original
walk and a new fictional event jersey. No real-person likeness or local presenter is read.
Usage after reduce_rival.py and Tools/Avatar/pack_studio_actor.py: bake_rival.py SOURCE TEMP.
"""
import io,hashlib,json,struct,sys,re
from pathlib import Path
import numpy as np
from PIL import Image
from scipy.spatial.transform import Rotation as Rot, Slerp
def read_model(file):
    f=io.BytesIO(file.read_bytes());assert f.read(8)==b'STAC2\r\n\0';count,parts=struct.unpack('<HH',f.read(4));assert count==24 and parts==1
    bones=[]
    for i in range(count):
        name=f.read(f.read(1)[0]).decode('ascii');parent,*pos=struct.unpack('<h3f',f.read(14));bones.append((name,parent,np.array(pos)))
    nv,ni,w,h,n=struct.unpack('<IIHHI',f.read(16))
    dt=np.dtype([('p','<f4',3),('n','<i2',3),('uv','<u2',2),('j','u1',4),('w','u1',4)])
    v=np.frombuffer(f.read(30*nv),dt).copy();ix=np.frombuffer(f.read(2*ni),'<u2').reshape(-1,3).copy();im=Image.open(io.BytesIO(f.read(n))).convert('RGB');assert not f.read()
    return bones,v,ix,im
def parse_glb(src):
    raw=src.read_bytes();assert hashlib.sha256(raw).hexdigest()=='fd28741177f5dda9942aa444b3035d11d07d80f7b70044445ececb1586d98d5f'
    jl=struct.unpack_from('<I',raw,12)[0];g=json.loads(raw[20:20+jl]);buf=raw[28+jl:]
    def acc(i):
        a=g['accessors'][i];v=g['bufferViews'][a['bufferView']];assert a['componentType']==5126
        n={'SCALAR':1,'VEC3':3,'VEC4':4}[a['type']];return np.ndarray((a['count'],n),'<f4',buf,v.get('byteOffset',0)+a.get('byteOffset',0),strides=(v.get('byteStride',4*n),4))
    return g,buf,acc
def rotations(src,bones,verts):
    g,_,acc=parse_glb(src);ns=g['nodes'];ani=next(a for a in g['animations'] if a['name']=='walk');skin=g['skins'][0]['joints'];cols={}
    for c in ani['channels']:
        s=ani['samplers'][c['sampler']];times=acc(s['input'])[:,0];data=acc(s['output']);field=c['target']['path']
        cols[c['target']['node'],field]=(times,data,s.get('interpolation','LINEAR'),Slerp(times,Rot.from_quat(data)) if field=='rotation' and s.get('interpolation','LINEAR')=='LINEAR' else None)
    def values(i,field,t):
        key=i,field
        if t is None or key not in cols:return ns[i].get(field,{'rotation':[0,0,0,1],'translation':[0,0,0],'scale':[1,1,1]}[field])
        ts,d,method,s=cols[key];ti=np.clip(t,ts[0],ts[-1])
        if method=='STEP':return d[max(0,np.searchsorted(ts,ti,side='right')-1)]
        if s is not None:return s(ti).as_quat()
        return [np.interp(ti,ts,d[:,j]) for j in range(d.shape[1])]
    def world(t):
        out={}
        def visit(i,parent):
            tr=np.eye(4);tr[:3,:3]=Rot.from_quat(values(i,'rotation',t)).as_matrix()@np.diag(values(i,'scale',t));tr[:3,3]=values(i,'translation',t);m=parent@tr;out[i]=m
            for ch in ns[i].get('children',[]):visit(ch,m)
        for i in g['scenes'][g.get('scene',0)]['nodes']:visit(i,np.eye(4))
        return out
    names={ns[i]['name']:i for i in skin};rest=world(None);point=lambda name:rest[names[name]][:3,3]
    right=point('RightArm')-point('LeftArm');right[1]=0;right/=np.linalg.norm(right);up=np.array([0.,1.,0.]);front=np.cross(right,up)
    if np.dot(point('LeftToeBase')-point('LeftFoot'),front)<0:front=-front
    basis=np.vstack([right,up,front]);parents=np.array([x[1] for x in bones]);points=np.array([x[2] for x in bones])
    def orientation(m):
        a=m[:3,:3];return a/np.linalg.norm(a,axis=0)
    samples=[]
    for phase in np.arange(16)/16:
        frame=world(phase);dw=np.array([basis@orientation(frame[names[name]])@orientation(rest[names[name]]).T@basis.T for name,_,_ in bones])
        samples.append(Rot.from_matrix([d if p<0 else dw[p].T@d for d,p in zip(dw,parents)]).as_quat())
    samples=np.array(samples);idle=np.array([Rot.from_quat(samples[:,j,:]).mean().as_quat() for j in range(len(bones))])
    def skin_pose(q):
        d=Rot.from_quat(q).as_matrix();w=[];p=[]
        for j,par in enumerate(parents):
            w.append(d[j] if par<0 else w[par]@d[j]);p.append(points[j] if par<0 else p[par]+w[par]@(points[j]-points[par]))
        w,p=np.array(w),np.array(p);v=verts['p'];js=verts['j'];weights=verts['w']/255
        sk=np.sum((np.einsum('nwij,nwj->nwi',w[js],v[:,None,:]-points[js])+p[js])*weights[:,:,None],axis=1)
        return sk,p
    lifts=[];stride=[]
    for q in [idle,*samples]:
        v,p=skin_pose(q);lifts.append(-v[:,1].min());stride.append(p[names_index(bones,'LeftFoot'),2]-p[names_index(bones,'RightFoot'),2])
        assert np.max(np.ptp(v,axis=0))<2.1 and np.ptp(v[:,1])>1.49
    assert np.ptp(stride)>0.32 and max(abs(x) for x in lifts)<.20,(np.ptp(stride),lifts)
    print('Ground-corrected %d poses; measured opposed-foot stride %.3f m'%(len(lifts),np.ptp(stride)))
    def interp(a,b,t):
        dots=(a*b).sum(1);b=b*np.where(dots<0,-1.,1.)[:,None];ang=np.arccos(np.clip(abs(dots),0.,1.));div=np.maximum(1.e-9,np.sin(ang));sm=ang<.001
        return a*np.where(sm,1.-t,np.sin((1.-t)*ang)/div)[:,None]+b*np.where(sm,t,np.sin(t*ang)/div)[:,None]
    grid=np.empty((64,5))
    for k in range(64):
        a=k//4;walk=interp(samples[a],samples[(a+1)%16],(k%4)/4.)
        for j in range(5):
            v,_=skin_pose(interp(idle,walk,j*.25));grid[k,j]=-v[:,1].min()
    assert np.max(abs(grid))<.2
    return np.array([idle,*samples]),lifts,grid
def names_index(bones,key):return next(i for i,x in enumerate(bones) if x[0]==key)
def jersey(vertices,ix,source):
    size=768;im=np.array(source.resize((size,size),Image.Resampling.LANCZOS),float);orig=im.copy();v=vertices['p'];uv=vertices['uv'].astype(float)/65535;uv[:,1]=1-uv[:,1];uv=uv*size-.5
    # UV-space coverage is derived from the real body surface, never a guessed rectangular
    # patch on a packed atlas. Protect skin on the low-contrast sleeve cuffs and neckline.
    for t in ix:
        pts=v[t]
        if pts[:,1].max()<.92 or pts[:,1].min()>1.55:continue
        a,b,c=uv[t];lo=np.maximum(0,np.floor(np.minimum.reduce([a,b,c])).astype(int));hi=np.minimum(size-1,np.ceil(np.maximum.reduce([a,b,c])).astype(int))
        if np.any(hi<lo):continue
        yy,xx=np.mgrid[lo[1]:hi[1]+1,lo[0]:hi[0]+1];A=b-a;B=c-a;det=A[0]*B[1]-A[1]*B[0]
        if abs(det)<1.e-6:continue
        u=((xx-a[0])*B[1]-(yy-a[1])*B[0])/det;w=(A[0]*(yy-a[1])-A[1]*(xx-a[0]))/det
        x,y,z=(pts[0]+u[:,:,None]*(pts[1]-pts[0])+w[:,:,None]*(pts[2]-pts[0])).transpose(2,0,1)
        px=orig[yy,xx];lum=px@np.array([.26,.58,.16]);cloth=(u>=-.002)&(w>=-.002)&(u+w<=1.002)&(y>.972)&(y<1.533)&(abs(x)<.32)&((px.max(2)-px.min(2))<.23*lum+7)
        stripe=(np.abs(y-(1.325+.19*np.abs(x)))<.010)|(np.abs(y-(1.360+.19*np.abs(x)))<.005)
        # Diamond split number-mark is deliberately our own team mark, not a real emblem.
        diamond=(z>.01)&(np.abs(x+.102)+np.abs(y-1.416)<.026)&(np.abs(x+.102)>.003)
        dye=np.array([.32,.78,.81])[None,None,:]*(lum[:,:,None]+28)*.90
        dye[stripe|diamond]=np.clip((lum[stripe|diamond,None]*.55+124)*np.array([.94,.97,1.]),0,255)
        im[yy[cloth],xx[cloth]]=np.clip(dye[cloth],0,255)
    modified=np.max(np.abs(im-orig),axis=2)>12;assert .03<modified.mean()<.55,modified.mean();print('Jersey recolored %.1f%% of atlas'%(modified.mean()*100));return Image.fromarray(im.astype('u1'))
def bytes_file(name,data):
    out.joinpath(name).write_bytes(data)
def meta(name,srcname):
    p=out/name;text='\n'.join(x.rstrip() for x in (out/(srcname+'.meta')).read_text().splitlines())+'\n'
    if name.endswith('.jpg'):text=text.replace('nPOTScale: 1','nPOTScale: 0')
    p.with_name(name+'.meta').write_text(re.sub(r'guid: [a-f0-9]{32}',lambda m:'guid: '+hashlib.sha256(('rival-sport:'+name).encode()).hexdigest()[:32],text,count=1))
def main(src,temp):
    near,far=[read_model(temp/('lod%d.studioactor'%i)) for i in range(2)];bones=near[0]
    assert [x[0] for x in bones]==[x[0] for x in far[0]] and max(np.linalg.norm(a[2]-b[2])for a,b in zip(bones,far[0]))<.005
    with io.BytesIO() as small:Image.new('RGB',(1,1)).save(small,'JPEG');swatch=small.getvalue()
    buf=io.BytesIO();buf.write(b'STAC2\r\n\0'+struct.pack('<HH',len(bones),2))
    for name,p,x in bones:
        b=name.encode();buf.write(struct.pack('<B',len(b))+b+struct.pack('<h3f',p,*x))
    for _,v,ix,_ in (near,far):
        buf.write(struct.pack('<IIHHI',len(v),ix.size,1,1,len(swatch))+v.tobytes()+ix.tobytes()+swatch)
    bytes_file('RivalAthlete.bytes',buf.getvalue());meta('RivalAthlete.bytes','ContourMeshes.bytes')
    tex=jersey(near[1],near[2],near[3]);tex.save(out/'RivalClub_Color.jpg',quality=90,subsampling=0,optimize=True);meta('RivalClub_Color.jpg','DepotConcrete_Color.jpg')
    g,bin,_=parse_glb(src);mu=g['materials'][g['meshes'][0]['primitives'][0]['material']];normal=g['images'][g['textures'][mu['normalTexture']['index']]['source']];bv=g['bufferViews'][normal['bufferView']];offset=bv.get('byteOffset',0)
    n=Image.open(io.BytesIO(bin[offset:offset+bv['byteLength']])).convert('RGB').resize((512,512),Image.Resampling.LANCZOS);a=np.array(n,float)/127.5-1.;a/=np.maximum(1e-8,np.linalg.norm(a,axis=2,keepdims=True));Image.fromarray(np.uint8(np.clip((a+1)*127.5,0,255))).save(out/'RivalClub_Normal.jpg',quality=88,subsampling=0,optimize=True);meta('RivalClub_Normal.jpg','DepotConcrete_Normal.jpg')
    mr=g['images'][g['textures'][mu['pbrMetallicRoughness']['metallicRoughnessTexture']['index']]['source']];bv=g['bufferViews'][mr['bufferView']];o=bv.get('byteOffset',0)
    t=np.array(Image.open(io.BytesIO(bin[o:o+bv['byteLength']])).convert('RGB').resize((256,256),Image.Resampling.LANCZOS));p=np.zeros((256,256,4),'u1');p[:,:,1:3]=255;p[:,:,3]=255-t[:,:,1];Image.fromarray(p).save(out/'RivalClub_Mask.png',optimize=True);meta('RivalClub_Mask.png','DepotConcrete_Mask.png')
    text=(out/'DepotConcrete.mat').read_text().replace('m_Name: DepotConcrete','m_Name: КОНТУР • форма виртуального клуба')
    for kind,ext in [('Color','jpg'),('Normal','jpg'),('Mask','png')]:
        gid=lambda n:re.search(r'guid: ([a-f0-9]{32})',(out/(n+'.meta')).read_text())[1]
        text=text.replace(gid('DepotConcrete_'+kind+'.'+ext),gid('RivalClub_'+kind+'.'+ext))
    (out/'RivalClub.mat').write_text(text.replace('b: 0.968627','b: 1.000000').replace('g: 0.992157','g: 1.000000'));meta('RivalClub.mat','DepotConcrete.mat')
    q,lifts,grid=rotations(src,bones,near[1]);b=io.BytesIO();b.write(b'RWK2'+struct.pack('<HH',len(bones),len(q)))
    for frame,lift in zip(q,lifts):b.write(struct.pack('<f',lift)+np.int16(np.clip(np.rint(frame*32767),-32767,32767)).astype('<i2').tobytes())
    b.write(np.int16(np.rint(grid*10000)).astype('<i2').tobytes())
    bytes_file('RivalWalk.bytes',b.getvalue());meta('RivalWalk.bytes','ContourMeshes.bytes')
    print('Rival: %d + %d triangles, shared 768px event jersey, 512px tangent normals, 24 bones and one native sport motion.'%(len(near[2]),len(far[2])))
if __name__=='__main__':
    out=Path(__file__).resolve().parents[2]/'Assets/StreamerLife/Computer/Resources/Volna';main(*map(Path,sys.argv[1:3]))
