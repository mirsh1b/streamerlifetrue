"""Derive HDRP maps only from the 21 manifest-verified CC0 images. No source atlas.
Call from checkout root: python3 Assets/.../bake_finishes.py /path/to/verified/ph
Pillow and numpy needed during authoring only. No downloads or imports at runtime.
"""
from pathlib import Path
import hashlib, json, re, sys
import numpy as np
from PIL import Image
HERE=Path(__file__).resolve().parent;env=HERE.parent.parent;root=env/'Resources/StarterDorm';old=env/'Resources/ApartmentArt'
cache=Path(sys.argv[1]);listing=json.loads((HERE/'texture-source-manifest.json').read_text())['sources']
for entry in listing:
    f=cache/entry['file'];assert f.stat().st_size==entry['bytes'] and hashlib.sha256(f.read_bytes()).hexdigest()==entry['sha256'],f

def guid(p):return hashlib.sha256(('streamer-dorm-finish/'+p.relative_to(root).as_posix()).encode()).hexdigest()[:32]
def meta(p,template):
    text=template.read_text();Path(str(p)+'.meta').write_text(re.sub(r'guid: [a-f0-9]{32}','guid: '+guid(p),text,count=1))
def load(f,maxsize):
    im=Image.open(f).convert('RGB');im.thumbnail((maxsize,maxsize),Image.Resampling.LANCZOS)
    return im
# Two wallpaper/paint faces, used but intact parquet and furniture; keep original initial
# finish meaning and renderer keys so the wall/floor/curtain customization remains compatible.
sets=[
 ('Paper','decrepit_wallpaper',1024,['Accent']),
 ('Paint','painted_plaster_wall',768,['Plaster']),
 ('Boards','old_wooden_floor_02',1024,['OakFloor']),
 ('Veneer','wood_cabinet_worn_long',768,['Console','Walnut']),
 ('Desktop','wood_table_worn',768,['Wood']),
 ('Woven','fabric_pattern_05',512,['Linen']),
 ('Tapestry','dirty_carpet',768,['Rug'])]
materials=root/'Materials';materials.mkdir(exist_ok=True);meta(materials,old/'Materials.meta')
for key,scan,size,targets in sets:
    folder=cache/scan; color=next((p for p in (folder/'diff.jpg',folder/'col_01.jpg') if p.exists()))
    files={};templ=old/'Materials/Plaster.mat'
    for suf,file in [('Color',color),('Normal',folder/'nor_gl.jpg'),('Mask',folder/'arm.jpg')]:
        im=load(file,size);ext='.png' if suf=='Mask' else '.jpg';dest=root/(key+'_'+suf+ext)
        if suf=='Mask':
            # ARM (AO,Rough,Metal) -> HDRP (Metal,AO,DetailMask,Smoothness). Quantize only
            # mask values to 6-bit equivalent and keep maps at half source resolution; color
            # and tangent normals retain their higher native game resolution.
            im.thumbnail((size//2,size//2),Image.Resampling.LANCZOS);a=np.array(im,dtype=np.uint8)
            mask=np.stack((a[:,:,2],a[:,:,0],np.full_like(a[:,:,0],255),255-a[:,:,1]),axis=2)
            mask[:,:,:2]=(mask[:,:,:2]//4)*4;mask[:,:,3]=(mask[:,:,3]//4)*4
            Image.fromarray(mask).save(dest,optimize=True)
        elif suf=='Normal':
            a=np.array(im,dtype=np.float32)/127.5-1;a/=np.maximum(1e-7,np.linalg.norm(a,axis=2,keepdims=True))
            Image.fromarray(np.uint8(np.clip(127.5*(a+1),0,255))).save(dest,quality=88,subsampling=0,optimize=True)
        else: im.save(dest,quality=88,subsampling=0,optimize=True)
        meta(dest,old/('Plaster_'+suf+ext+'.meta'));files[suf]=guid(dest)
    for target in targets:
        p=materials/(target+'.mat');text=templ.read_text().replace('m_Name: Plaster','m_Name: Dorm '+target)
        for ref,suf in [('_BaseColorMap','Color'),('_NormalMap','Normal'),('_MaskMap','Mask')]:
            text=re.sub(r'(- '+ref+r':\n        m_Texture: \{fileID: 2800000, guid: )[a-f0-9]{32}',lambda m:m[1]+files[suf],text)
        tints={'Accent':(.93,.88,.80),'Plaster':(.98,.96,.89),'Rug':(.76,.64,.49),'Linen':(.67,.63,.53)}
        c=tints.get(target,(1.,.98,.95));text=re.sub(r'_BaseColor: \{[^}]+\}',f'_BaseColor: {{r: {c[0]}, g: {c[1]}, b: {c[2]}, a: 1}}',text)
        text=re.sub(r'_NormalScale: [^\n]+','_NormalScale: '+('0.40' if target in ('Rug','Linen') else '0.65'),text)
        p.write_text(text);meta(p,old/'Materials/Plaster.mat.meta')
print('Verified 21/21 CC0 source images; seven photo surfaces and eight persistent HDRP material overrides.')
