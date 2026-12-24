"""Pack ONE explicitly selected, embedded humanoid GLB to bounded data-only .studioactor.
Python 3 + numpy, scipy, Pillow. No Unity, network, scene scripts or external textures.
For the public CC0 source, run reduce_studio_glb.py first. Existing source is never changed.
"""
import argparse, io, json, math, struct
from pathlib import Path
import numpy as np
from PIL import Image
from scipy.spatial.transform import Rotation
TYPES={5121:'<u1',5123:'<u2',5125:'<u4',5126:'<f4'}
SHAPES={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4,'MAT4':16}
def pack(src,dst):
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
            material=g['materials'][prim['material']]['pbrMetallicRoughness'];t=g['textures'][material['baseColorTexture']['index']]['source'];v=g['bufferViews'][g['images'][t]['bufferView']];o=v.get('byteOffset',0)
            with Image.open(io.BytesIO(buf[o:o+v['byteLength']])) as im:
                if max(im.size)>8192:raise ValueError('Texture too large')
                im=im.convert('RGB');im.thumbnail((1024,1024),Image.Resampling.LANCZOS);stream=io.BytesIO();im.save(stream,'JPEG',quality=90,optimize=True)
                tex=stream.getvalue();sz=im.size
            parts.append((points,norm,uv,j,q,tris,tex,sz))
    assert 0<len(parts)<=16 and sum(len(x[0]) for x in parts)<=100000 and maxY-minY>.01
    factor=1.78/(maxY-minY);adj=np.array([0,-minY,0]);out=io.BytesIO();w=out.write
    w(b'STAC2\r\n\x00');w(struct.pack('<HH',len(joint),len(parts)))
    for i in joint:
        name=nodes[i]['name'].encode('ascii');assert 0<len(name)<=60
        p=parents[i]
        while p!=-1 and p not in idx:p=parents[p]
        pos=((basis@(world[i][:3,3]-origin))+adj)*factor
        w(struct.pack('<B',len(name)));w(name);w(struct.pack('<h3f',idx.get(p,-1),*pos))
    vfmt=np.dtype([('p','<f4',(3,)),('n','<i2',(3,)),('uv','<u2',(2,)),('j','u1',(4,)),('w','u1',(4,))])
    for pts,nor,uv,j,q,tris,tex,sz in parts:
        v=np.empty(len(pts),dtype=vfmt);v['p']=(pts+adj)*factor;v['n']=np.rint(nor*32767).clip(-32767,32767);v['uv']=np.rint(uv.clip(0,1)*65535);v['j']=j;v['w']=q
        w(struct.pack('<IIHHI',len(v),tris.size,*sz,len(tex)));w(v.tobytes());w(tris.astype('<u2').tobytes());w(tex)
    data=out.getvalue();assert len(data)<=12_000_000;dst.write_bytes(data)
    print(f'{dst.name}: {len(joint)} bones, {len(parts)} skinned surfaces, {sum(len(x[5]) for x in parts)} triangles, {len(data)} bytes, height 1.78 m.')
if __name__=='__main__':
    a=argparse.ArgumentParser(description=__doc__);a.add_argument('source',type=Path);a.add_argument('out',type=Path);o=a.parse_args()
    if o.source.resolve()==o.out.resolve():raise ValueError('Output must be separate.')
    pack(o.source,o.out)
