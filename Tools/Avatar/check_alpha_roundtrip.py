"""Synthetic-only STAC4 end-to-end check: build tiny three-vertex rig/texture GLBs, pack,
then run the actual C# parser. No existing model is read, no binary is published.
Python 3 + numpy, Pillow, scipy, local .NET 8.
"""
from pathlib import Path
import argparse, io, json, struct, subprocess, sys, tempfile
import numpy as np
from PIL import Image
from pack_studio_actor import pack

PATTERN=np.array([[0,32,128,254],[255,192,64,0],[12,80,160,240],[3,14,155,253]],dtype=np.uint8)
def build_glb(path,mode='OPAQUE',double=False,factor=1.,cutoff=None,invalid=None):
    blob=bytearray();views=[];accessors=[]
    def view(data,target=None):
        while len(blob)%4:blob.append(0)
        offset=len(blob);blob.extend(data)
        v={'buffer':0,'byteOffset':offset,'byteLength':len(data)}
        if target:v['target']=target
        views.append(v);return len(views)-1
    def accessor(data,component,kind,target=None):
        ix=view(data.tobytes(),target);accessors.append({'bufferView':ix,'componentType':component,'count':len(data),'type':kind});return len(accessors)-1
    pos=np.array([[-.1,0,.1],[.1,0,.1],[0,1.7,.1]],dtype='<f4')
    normals=np.array([[0,0,1]]*3,dtype='<f4')
    uv=np.array([[0,0],[1,0],[.5,1]],dtype='<f4')
    joints=np.zeros((3,4),dtype='u1');weights=np.array([[1,0,0,0]]*3,dtype='<f4')
    indices=np.array([0,1,2],dtype='<u2')
    attrs={'POSITION':accessor(pos,5126,'VEC3',34962),'NORMAL':accessor(normals,5126,'VEC3',34962),
           'TEXCOORD_0':accessor(uv,5126,'VEC2',34962),'JOINTS_0':accessor(joints,5121,'VEC4',34962),
           'WEIGHTS_0':accessor(weights,5126,'VEC4',34962)}
    index=accessor(indices,5123,'SCALAR',34963)
    points=np.array([[0,.8,0],[0,1.5,0],[-.4,1.3,0],[.4,1.3,0],[-.1,.05,0],[.1,.05,0]],dtype='<f4')
    names=['Hips','Head','LeftArm','RightArm','LeftFoot','RightFoot']
    nodes=[{'name':n,'translation':(p if i==0 else p-points[0]).tolist()}for i,(n,p) in enumerate(zip(names,points))]
    nodes[0]['children']=list(range(1,6));nodes.append({'name':'SyntheticTriangle','mesh':0,'skin':0})
    inv=np.repeat(np.eye(4,dtype='<f4')[None],6,axis=0);inv[:,:3,3]=-points
    inverse=accessor(inv.transpose(0,2,1).copy().reshape(6,16),5126,'MAT4')
    # Arbitrary four-row alpha, an ordinary flat colour and flat normal/MR tests.
    base=np.zeros((4,4,4),dtype='u1');base[:,:,:3]=[190,110,65];base[:,:,3]=PATTERN
    base[PATTERN==0,:3]=0
    images=[];textures=[]
    for arr in [base,np.tile(np.array([128,128,255],dtype='u1'),(4,4,1)),
                np.tile(np.array([255,128,23],dtype='u1'),(4,4,1))]:
        png=io.BytesIO();Image.fromarray(arr).save(png,'PNG');images.append({'mimeType':'image/png','bufferView':view(png.getvalue())});textures.append({'source':len(images)-1})
    mat={'alphaMode':mode,'doubleSided':double,'pbrMetallicRoughness':{'baseColorTexture':{'index':0},
          'baseColorFactor':[1,1,1,factor],'metallicRoughnessTexture':{'index':2}},'normalTexture':{'index':1}}
    if cutoff is not None:mat['alphaCutoff']=cutoff
    if invalid=='uv':mat['pbrMetallicRoughness']['baseColorTexture']['texCoord']=1
    doc={'asset':{'version':'2.0'},'scene':0,'scenes':[{'nodes':[0,6]}],
         'nodes':nodes,'meshes':[{'primitives':[{'attributes':attrs,'indices':index,'material':0}]}],
         'skins':[{'joints':list(range(6)),'inverseBindMatrices':inverse}],
         'materials':[mat],'accessors':accessors,'bufferViews':views,'buffers':[{'byteLength':len(blob)}],
         'images':images,'textures':textures}
    j=json.dumps(doc,separators=(',',':')).encode();j+=b' '*((-len(j))%4)
    b=bytes(blob);b+=b'\0'*((-len(b))%4)
    raw=struct.pack('<4sII',b'glTF',2,12+8+len(j)+8+len(b))+struct.pack('<I4s',len(j),b'JSON')+j+struct.pack('<I4s',len(b),b'BIN\0')+b
    path.write_bytes(raw)
def main():
    p=argparse.ArgumentParser(description=__doc__);p.add_argument('--dotnet',default='dotnet');p.add_argument('--temp-parent',type=Path);a=p.parse_args()
    with tempfile.TemporaryDirectory(prefix='synthetic-avatar-alpha-',dir=a.temp_parent) as d:
        root=Path(d);files=[]
        for name,m,double,f,c,pbr,alpha in [
            ('legacy2','OPAQUE',False,1.,None,False,False),
            ('legacy3','OPAQUE',False,1.,None,True,False),
            ('opaque4','OPAQUE',True,1.,None,False,True),
            ('mask4','MASK',True,1.,.25,False,True),
            ('blend4','BLEND',True,.5,None,False,True)]:
            src=root/(name+'.glb');out=root/(name+'.studioactor');build_glb(src,m,double,f,c)
            pack(src,out,pbr,alpha);files.append(out)
        for i,kwargs in enumerate([{'mode':'UNKNOWN'},{'mode':'BLEND','double':'true'},
            {'mode':'MASK','cutoff':2.},{'mode':'BLEND','factor':1.5},{'mode':'BLEND','invalid':'uv'}]):
            src=root/f'invalid{i}.glb';out=root/f'invalid{i}.studioactor';build_glb(src,**kwargs)
            try:pack(src,out,alpha=True)
            except ValueError:assert not out.exists();continue
            raise RuntimeError('unsupported synthetic material accepted')
        # The legacy packet must not silently erase real alpha.
        src=root/'legacy-reject.glb';build_glb(src,'BLEND')
        try:pack(src,root/'bad.studioactor',pbr=True)
        except ValueError:assert not (root/'bad.studioactor').exists()
        else:raise RuntimeError('legacy RGB conversion silently discarded transparent material')
        code=Path(__file__).resolve().parent/'Checks/ActorChecks.csproj'
        subprocess.check_call([a.dotnet,'run','--project',str(code),'-c','Release','--','--alpha-only',*map(str,files)])
    print('PASS: synthetic GLB coverage preserved, malformed/unsupported inputs rejected; no native rendering claim.')
if __name__=='__main__':main()
