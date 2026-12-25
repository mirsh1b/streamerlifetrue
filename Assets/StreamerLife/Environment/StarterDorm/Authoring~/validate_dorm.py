"""Test final serialized apartment geometry (independent of the source baker)."""
import gzip, io, sys, struct, json, math
from pathlib import Path
import numpy as np
out=Path(sys.argv[1]);groups={};faces=0
for path in sorted(out.glob('*.bytes')):
    f=io.BytesIO(gzip.decompress(path.read_bytes()));assert f.read(4)==b'APT1'
    count=struct.unpack('<i',f.read(4))[0];assert 1<=count<=32
    parts={}
    for _ in range(count):
        key=f.read(f.read(1)[0]).decode();assert key not in parts
        nv,ni=struct.unpack('<ii',f.read(8));assert nv>0 and ni%3==0
        data=np.frombuffer(f.read(nv*32),'<f4').reshape(-1,8);ix=np.frombuffer(f.read(ni*4),'<i4').reshape(-1,3)
        assert ix.min()>=0 and ix.max()<nv and np.isfinite(data).all()
        assert np.max(abs(np.linalg.norm(data[:,3:6],axis=1)-1))<.002
        t=data[ix,:3];cross=np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0]);area=np.linalg.norm(cross,axis=1)
        assert area.min()>1e-9,(path,key,area.min())
        dot=(cross[:,None,:]*data[ix,3:6]).sum(axis=2)/area[:,None];assert dot.min()>-.015,(path,key,dot.min())
        parts[key]=t;faces+=len(t)
    assert not f.read(1);groups[path.stem]=parts
def hit(t,pt,ray):
    e1=t[:,1]-t[:,0];e2=t[:,2]-t[:,0];q=np.cross(np.broadcast_to(ray,e2.shape),e2);det=np.sum(e1*q,axis=1);ok=np.abs(det)>1e-7
    inv=np.zeros_like(det);inv[ok]=1/det[ok];v=pt-t[:,0];u=np.sum(v*q,axis=1)*inv;r=np.cross(v,e1)
    b=r@ray*inv;dist=(e2*r).sum(axis=1)*inv
    ds=dist[ok&(u>=-1e-6)&(b>=-1e-6)&(u+b<=1.00001)&(dist>1e-5)]
    return ds.min() if len(ds) else 1e10
def tris(*zones):return np.concatenate([a for zone in zones for a in groups[zone].values()])
shell=tris('Shell','Entry','Blackout');origin=np.array([-.1,1.31,.59])
rays=0
for h in np.linspace(-1.45,1.45,17):
    for a in np.arange(.123,math.tau+.123,.061):
        d=np.array([math.cos(a)*math.cos(h),math.sin(h),math.sin(a)*math.cos(h)]);ds=hit(shell,origin,d)
        assert ds<5.0,(d,ds)
        rays+=1
# Grazing ceiling-wall intersections were not sampled by the coarse radial rays.
# Use a valid interior origin and rays toward the exact original 5mm wall slit.
ceilingSeams=0
for x,z in [(1.9,0),(-1.9,0),(0,1.9),(0,-1.9)]:
    for off in np.linspace(-1.73,1.73,39):
        for h in np.linspace(2.486,2.507,23):
            o=np.array([0.,2.44,0.]);p=np.array([x if x else off,h,z if z else off])
            d=p-o;d/=np.linalg.norm(d);assert hit(shell,o,d)<3.,(p,d);ceilingSeams+=1
# Actual closed fabric rather than relying on the solid physics wall or black clear color.
cur=tris('Blackout')
for x in np.linspace(.14,.94,9):
    for y in np.linspace(.87,1.96,9):
        p=np.array([x,y,-1.4]);assert hit(cur,p,np.array([0,0,-1]))<.55
# Real mattress vs real woven duvet, not just a nominal bounding box. A previous
# low-frequency fold intersected the mattress leaving obvious islands on the sleep surface.
top=groups['Bedding']['Rug'];mattress=groups['Bed']['Linen'];down=np.array([0.,-1.,0.])
bedchecks=0
for x in np.linspace(-1.27,-.30,26):
    for z in np.linspace(-1.18,.355,39):
        origin=np.array([x,1.,z]);duvet=hit(top,origin,down);bed=hit(mattress,origin,down)
        assert bed<1. and duvet<1. and bed-duvet>.009,(x,z,bed-duvet)
        bedchecks+=1
# Ensure hanging sides face out; unlike the offline DCC material, HDRP normally
# culls the back of a one-sided duvet when viewed from the entrance.
span=np.ptp(top[:,:,1],axis=1)>.085;centers=top.mean(axis=1);outward=np.cross(top[:,1]-top[:,0],top[:,2]-top[:,0])
for flag,axis,sign,count in [(span&(centers[:,0]<-1.307),0,-1,48),(span&(centers[:,0]>-.266),0,1,48),(span&(centers[:,2]>.385),2,1,32)]:
    assert flag.sum()==count and np.all(outward[flag,axis]*sign>0),(flag.sum(),count)
# Closed *authored* panel geometry should never cross the parcel shelf or walk
# collision. A loose open leaf used to cross the top of the wall-mounted console.
wardrobe=groups['Wardrobe']['Console']
assert wardrobe[:,:,0].min()>1.145
assert wardrobe[:,:,2].min()>.745 and wardrobe[:,:,2].max()<1.965
shelf=groups['Entry']['Wood'];gap=wardrobe[:,:,0].min()-shelf[:,:,0].max()
assert gap>.20, gap
for z in np.r_[np.linspace(.76,1.345,37),np.linspace(1.367,1.947,37)]:
    for y in np.linspace(.07,1.94,17):
        p=np.array([.90,y,z]);dist=hit(wardrobe,p,np.array([1.,0,0]))
        assert .23<dist<.32,(p,dist)
# The actual center seam should not be filled by a big front quad.
assert hit(wardrobe,np.array([.90,1.1,1.356]),np.array([1.,0,0]))>.75
# Functional bedside approach, safe entry and direct desk path in physical space. Clearance
# radius includes controller skin (.255 + .018); furniture bounds checked at body height.
obstacles=[(-1.31,-.27,-1.89,.42),(1.139,1.907,.745,1.965),(-.25,1.92,-1.91,-1.21),
           (-1.87,-1.305,1.09,1.61),(.285,.935,1.46,1.86),(1.13,1.83,-.84,.56)]
def clearance(x,z):
    d=min(x+1.9,1.9-x,z+1.9,1.9-z)
    for l,r,b,t in obstacles:d=min(d,math.hypot(max(l-x,0,x-r),max(b-z,0,z-t)))
    return d
for route in [[(-.35,1.2),(.2,.88),(.34,.51)],[(.34,.51),(.035,.24),(.035,-.47)],[(-.35,1.2),(-.89,1.20)]]:
    for a,b in zip(route,route[1:]):
        for t in np.linspace(0,1,33):assert clearance(*(np.asarray(a)*(1-t)+np.asarray(b)*t))>=.273
assert 'Linen' in groups['Blackout'] and 'GlobeGlass' in groups['CeilingLight']
assert {'Accent','Plaster','OakFloor','Ceiling'}<=set(groups['Shell'])
assert set(groups)>={'FridgeDoor','FridgeBody','Bed','Bedding','Wardrobe','WritingDesk'}
print(f'PASS: {len(groups)} authored regions / {faces} triangles, {rays} closed-shell rays, 81 blackout rays, {bedchecks} duvet clearances, routes incl. capsule skin, {ceilingSeams} grazing ceiling seams. CPU geometry only.')
