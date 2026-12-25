"""Pack ONE explicitly selected, embedded humanoid GLB to bounded data-only .studioactor.
Python 3 + numpy, scipy, Pillow. No Unity, network, scene scripts or external textures.
For the public CC0 source, run reduce_studio_glb.py first. Existing source is never changed.
"""
import argparse, io, json, math, struct, warnings
from pathlib import Path
import numpy as np
from PIL import Image
from scipy.spatial.transform import Rotation
TYPES={5121:'<u1',5123:'<u2',5125:'<u4',5126:'<f4'}
SHAPES={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4,'MAT4':16}
def pack(src,dst,pbr=False,alpha=False):
    if alpha:pbr=True
    if src.stat().st_size>48_000_000:raise ValueError('Use a smaller embedded GLB.')
    raw=src.read_bytes();magic,ver,total,jl,jt=struct.unpack_from('<4sIII4s',raw)
    assert (magic,ver,total,jt)==(b'glTF',2,len(raw),b'JSON') and jl<=2_000_000
    g=json.loads(raw[20:20+jl]);bl,bt=struct.unpack_from('<I4s',raw,20+jl);buf=raw[28+jl:]
    assert bl==len(buf) and bt==b'BIN\0' and len(g['skins'])==1 and not any('uri' in x for k in ('buffers','images')for x in g.get(k,[]))
    nodes=g['nodes'];world={};parents={}
    def walk(i,m,parent):
        assert i not in world and len(world)<1024
        n=nodes[i];loc=np.eye(4)
        if 'matrix' in n:loc=np.reshape(n['matrix'],(4,4)).T
        else:loc[:3,3]=n.get('translation',[0,0,0]);loc[:3,:3]=Rotation.from_quat(n.get('rotation',[0,0,0,1])).as_matrix()@np.diag(n.get('scale',[1,1,1]))
        world[i]=m@loc;parents[i]=parent
        for ch in n.get('children',[]):walk(ch,world[i],i)
    for n in g['scenes'][g.get('scene',0)]['nodes']:walk(n,np.eye(4),-1)
    def acc(i):
        a=g['accessors'][i];v=g['bufferViews'][a['bufferView']];ty=np.dtype(TYPES[a['componentType']]);dim=SHAPES[a['type']]
        assert 0<a['count']<=1_000_000 and not a.get('sparse')
        x=np.ndarray((a['count'],dim),dtype=ty,buffer=buf,offset=v.get('byteOffset',0)+a.get('byteOffset',0),strides=(v.get('byteStride',ty.itemsize*dim),ty.itemsize))
        return x.astype(float)/np.iinfo(ty).max if a.get('normalized') and ty.kind=='u' else x
    skin=g['skins'][0];srcj=skin['joints']
    inverse=acc(skin['inverseBindMatrices']).reshape(-1,4,4).transpose(0,2,1)
    rest=np.array([world[j]@ib for j,ib in zip(srcj,inverse)])
    # glTF ignores skinned mesh-node TRS at draw time. Recover the true common bind frame from the bones.
    # Inconsistent matrices mean a non-rest input: reject rather than produce an exploded character.
    if not np.isfinite(rest).all() or np.max(np.abs(rest-rest[0]))>1e-3:raise ValueError('Export in the bind pose.')
    bind=rest[0];joint=[i for i in world if i in srcj];assert len(srcj)==len(joint)<=128
    idx={j:n for n,j in enumerate(joint)}
    names={nodes[i]['name'].lower():i for i in joint};assert len(names)==len(joint)
    for k in ('hips','head','leftarm','rightarm','leftfoot','rightfoot'):assert k in names
    point=lambda n:world[names[n]][:3,3]
    right=point('rightarm')-point('leftarm');right[1]=0;right/=np.linalg.norm(right)
    up=np.array([0.,1.,0.]);front=np.cross(right,up)
    if 'lefttoebase' in names and np.dot(point('lefttoebase')-point('leftfoot'),front)<0:front=-front
    basis=np.vstack((right,up,front));origin=point('hips').copy();origin[1]=0
    def rgb_map(slot,size):
        if slot.get('texCoord',0)!=0 or slot.get('extensions'):
            raise ValueError('Material uses an unsupported texture coordinate transform.')
        t=g['textures'][slot['index']]['source'];v=g['bufferViews'][g['images'][t]['bufferView']]
        at=v.get('byteOffset',0)
        with Image.open(io.BytesIO(buf[at:at+v['byteLength']])) as image:
            if min(image.size)<1 or max(image.size)>8192:raise ValueError('Texture too large.')
            return np.asarray(image.convert('RGB').resize(size,Image.Resampling.BILINEAR),dtype=float)/255
    def coverage(mat):
        value=mat.get('alphaMode','OPAQUE')
        modes={'OPAQUE':0,'MASK':1,'BLEND':2}
        if not isinstance(value,str) or value not in modes:
            raise ValueError('Unsupported glTF alpha mode.')
        double=mat.get('doubleSided',False)
        if type(double) is not bool:raise ValueError('Invalid doubleSided.')
        mode=modes[value]
        cutoff=mat.get('alphaCutoff',.5) if mode==1 else 0.
        if type(cutoff) not in (int,float) or not math.isfinite(cutoff) or not 0<=cutoff<=1:
            raise ValueError('Unsupported alpha cutoff; expected 0..1.')
        if not alpha and mode:
            raise ValueError('MASK/BLEND requires --alpha (STAC4 retains the actual coverage).')
        if not alpha and double:
            # Keep the existing public opaque fallback recipe reproducible when
            # explicitly preparing an older Player, without claiming sidedness.
            warnings.warn('STAC2/3 do not retain opaque double-sided materials; use --alpha for STAC4.',stacklevel=2)
        return mode,int(double),int(round(cutoff*65535))
    def color_factor(mat):
        v=mat.get('baseColorFactor',[1,1,1,1])
        if not isinstance(v,list) or len(v)!=4 or any(type(c) not in (int,float) or not math.isfinite(c) or not 0<=c<=1 for c in v):
            raise ValueError('Invalid glTF baseColorFactor.')
        return np.asarray(v,dtype=float)
    def color_map(material,mode):
        slot=material['baseColorTexture']
        if slot.get('texCoord',0)!=0 or slot.get('extensions'):
            raise ValueError('Base color uses an unsupported texture coordinate transform.')
        t=g['textures'][slot['index']]['source'];v=g['bufferViews'][g['images'][t]['bufferView']];o=v.get('byteOffset',0)
        with Image.open(io.BytesIO(buf[o:o+v['byteLength']])) as im:
            if min(im.size)<1 or max(im.size)>8192:raise ValueError('Texture too large')
            # Preserve the legacy opaque codec for STAC2/3. STAC4 explicitly
            # retains authored coverage and bakes the glTF linear colour factor.
            im=im.convert('RGBA' if alpha and mode else 'RGB')
            im.thumbnail((1024,1024),Image.Resampling.LANCZOS);sz=im.size
            raw_alpha=b''
            if alpha:
                f=color_factor(material)
                pixels=np.asarray(im,dtype=np.uint8)
                if mode:
                    plane=np.rint(pixels[...,3].astype(float)*f[3]).astype(np.uint8)
                    raw_alpha=plane.tobytes(order='C') # source image rows, top first
                    rgb=pixels[...,:3].copy()
                    # Preserve every nonzero-coverage texel; pad only fully
                    # transparent colours from their nearest covered neighbour.
                    # This prevents a black matte bleeding into JPEG/mip edges.
                    if np.any(plane==0) and np.any(plane!=0):
                        from scipy.ndimage import distance_transform_edt
                        transparent=plane==0
                        nearest=distance_transform_edt(transparent,return_distances=False,return_indices=True)
                        rgb[transparent]=rgb[nearest[0][transparent],nearest[1][transparent]]
                else:rgb=pixels.copy()
                if np.any(f[:3]!=1.):
                    rgb=rgb.astype(float)/255.
                    linear=np.where(rgb<=.04045,rgb/12.92,((rgb+.055)/1.055)**2.4)*f[:3]
                    rgb=np.rint(np.where(linear<=.0031308,linear*12.92,1.055*linear**(1/2.4)-.055)*255).clip(0,255).astype(np.uint8)
                im=Image.fromarray(rgb,'RGB')
            stream=io.BytesIO()
            options={'quality':90,'optimize':True}
            if alpha:options['subsampling']=0
            im.save(stream,'JPEG',**options)
            return stream.getvalue(),sz,raw_alpha
    def jpeg(pixels):
        out=io.BytesIO()
        Image.fromarray(np.rint(np.clip(pixels,0,1)*255).astype('uint8')).save(out,'JPEG',quality=95,subsampling=0,optimize=True)
        return out.getvalue()
    def pbr_maps(mat,size):
        normal=b'';surface=b''
        nr=mat.get('normalTexture')
        if nr:
            rgb=rgb_map(nr,size)*2-1
            # The game stores UV (u, 1-v). Its rebuilt tangent frame reverses the original V axis.
            # glTF tangent-space +Y must reverse accordingly; do not apply an sRGB transfer.
            rgb[...,1]*=-1
            rgb[...,:2]*=float(nr.get('scale',1))
            rgb/=np.maximum(np.linalg.norm(rgb,axis=2,keepdims=True),1e-7)
            normal=jpeg(rgb*.5+.5)
        mr=mat['pbrMetallicRoughness']
        source=mr.get('metallicRoughnessTexture')
        ao=mat.get('occlusionTexture')
        if source or ao:
            p=np.ones((size[1],size[0],3))
            if source:p=rgb_map(source,size)
            metallic=p[...,2]*float(mr.get('metallicFactor',1))
            smoothness=1-p[...,1]*float(mr.get('roughnessFactor',1))
            occ=np.ones_like(metallic)
            if ao:
                occ=1+(rgb_map(ao,size)[...,0]-1)*float(ao.get('strength',1))
            # Packet RGB is metallic/occlusion/smoothness; the renderer expands to HDRP R/G/0/A.
            surface=jpeg(np.stack((metallic,occ,smoothness),axis=2))
        return (normal,surface)
    parts=[];minY=100;maxY=-100
    for ni,m in world.items():
        n=nodes[ni]
        if 'mesh' not in n or n.get('skin')!=0:continue
        mw=bind[:3,:3];G=basis@mw;offset=basis@(bind[:3,3]-origin)
        for prim in g['meshes'][n['mesh']]['primitives']:
            a=prim['attributes'];points=acc(a['POSITION'])@G.T+offset;norm=acc(a['NORMAL'])@np.linalg.inv(G)
            norm/=np.maximum(1e-9,np.linalg.norm(norm,axis=1)[:,None]);uv=acc(a['TEXCOORD_0']).copy();uv[:,1]=1-uv[:,1];assert np.isfinite(points).all()
            tris=acc(prim['indices']).reshape(-1,3).copy();assert len(points)<=65535 and len(tris)<=110000 and tris.max()<len(points)
            if np.linalg.det(G)<0:tris=tris[:,[0,2,1]]
            j=np.array([idx[i]for i in srcj],dtype='u1')[acc(a['JOINTS_0'])]
            w=acc(a['WEIGHTS_0']).astype(float);w/=np.maximum(1e-9,w.sum(1)[:,None]);assert np.min(w.max(1))>.20
            q=np.rint(255*w).astype(int);k=np.argmax(w,axis=1);q[np.arange(len(q)),k]+=255-q.sum(1);assert q.min()>=0 and q.max()<=255
            minY=min(minY,points[:,1].min());maxY=max(maxY,points[:,1].max())
            mat=g['materials'][prim['material']];material=mat['pbrMetallicRoughness']
            mode,double,cutoff=coverage(mat);tex,sz,raw_alpha=color_map(material,mode)
            parts.append((points,norm,uv,j,q,tris,tex,sz,*(pbr_maps(mat,sz) if pbr else (b'',b'')),mode,double,cutoff,raw_alpha))
    assert 0<len(parts)<=16 and sum(len(x[0]) for x in parts)<=100000 and maxY-minY>.01
    factor=1.78/(maxY-minY);adj=np.array([0,-minY,0]);out=io.BytesIO();w=out.write
    w(b'STAC4\r\n\x00' if alpha else b'STAC3\r\n\x00' if pbr else b'STAC2\r\n\x00');w(struct.pack('<HH',len(joint),len(parts)))
    for i in joint:
        name=nodes[i]['name'].encode('ascii');assert 0<len(name)<=60
        p=parents[i]
        while p!=-1 and p not in idx:p=parents[p]
        pos=((basis@(world[i][:3,3]-origin))+adj)*factor
        w(struct.pack('<B',len(name)));w(name);w(struct.pack('<h3f',idx.get(p,-1),*pos))
    vfmt=np.dtype([('p','<f4',(3,)),('n','<i2',(3,)),('uv','<u2',(2,)),('j','u1',(4,)),('w','u1',(4,))])
    for pts,nor,uv,j,q,tris,tex,sz,normal,surface,mode,double,cutoff,raw_alpha in parts:
        v=np.empty(len(pts),dtype=vfmt);v['p']=(pts+adj)*factor;v['n']=np.rint(nor*32767).clip(-32767,32767);v['uv']=np.rint(uv.clip(0,1)*65535);v['j']=j;v['w']=q
        w(struct.pack('<IIHHI',len(v),tris.size,*sz,len(tex)))
        if pbr:w(struct.pack('<II',len(normal),len(surface)))
        if alpha:
            # STAC3 prefix followed by mode, double-sided, 16-bit cutoff and
            # raw top-down alpha count. Opaque has no alpha bytes.
            assert len(raw_alpha)==(sz[0]*sz[1] if mode else 0)
            w(struct.pack('<BBHI',mode,double,cutoff,len(raw_alpha)))
        assert max(len(tex),len(normal),len(surface))<=1_600_000
        w(v.tobytes());w(tris.astype('<u2').tobytes());w(tex)
        if pbr:w(normal);w(surface)
        if alpha:w(raw_alpha)
        if out.tell()>12_000_000:raise ValueError('Packet exceeds 12 MB; reduce textures or choose a smaller model.')
    data=out.getvalue();assert len(data)<=12_000_000;dst.write_bytes(data)
    print(f'{dst.name}: {len(joint)} bones, {len(parts)} skinned surfaces, {sum(len(x[5]) for x in parts)} triangles, {len(data)} bytes, height 1.78 m.')
if __name__=='__main__':
    a=argparse.ArgumentParser(description=__doc__);a.add_argument('source',type=Path);a.add_argument('out',type=Path);a.add_argument('--pbr',action='store_true',help='STAC3: retain real tangent normals and metallic/roughness');a.add_argument('--alpha',action='store_true',help='STAC4: preserve alpha coverage, double-sided rendering and PBR');o=a.parse_args()
    if o.source.resolve()==o.out.resolve():raise ValueError('Output must be separate.')
    pack(o.source,o.out,o.pbr,o.alpha)
