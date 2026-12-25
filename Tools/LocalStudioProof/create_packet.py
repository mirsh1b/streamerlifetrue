#!/usr/bin/env python3
"""Make an anonymous calibration mannequin from original math; never read an input model.
The tiny grayscale JPEG is authored here as a valid baseline DCT zero block. No external data.
"""
import argparse
from pathlib import Path
import struct
import uuid

def jpeg():
    def marker(i,p):
        return bytes([255,i])+struct.pack(">H",len(p)+2)+p
    # 8x8 single grayscale component, one quantization table, minimal DC/AC Huffman tables.
    counts=bytes([1]+[0]*15)
    return (b"\xff\xd8"+marker(0xdb,b"\0"+bytes([1]*64))+
        marker(0xc0,bytes([8,0,8,0,8,1,1,0x11,0]))+
        marker(0xc4,b"\0"+counts+b"\0")+marker(0xc4,b"\x10"+counts+b"\0")+
        marker(0xda,bytes([1,1,0,0,63,0]))+b"\x3f\xff\xd9")

def packet():
    joints=[("Hips",-1,(0,.94,0)),("Spine",0,(0,1.06,0)),("Spine1",1,(0,1.23,0)),("Spine2",2,(0,1.35,0)),
            ("Neck",3,(0,1.47,0)),("Head",4,(0,1.59,0))]
    for sign,label in ((-1,"Left"),(1,"Right")):
        i=len(joints)
        joints.extend([(label+"Shoulder",3,(sign*.08,1.33,0)),(label+"Arm",i,(sign*.18,1.32,0)),
                       (label+"ForeArm",i+1,(sign*.34,1.04,.04)),(label+"Hand",i+2,(sign*.48,.78,.07)),
                       (label+"UpLeg",0,(sign*.10,.91,0)),(label+"Leg",i+4,(sign*.11,.51,0)),(label+"Foot",i+5,(sign*.11,.12,.03))])
    assert len(joints)==20
    positions={n:(i,p) for i,(n,_,p) in enumerate(joints)}
    verts=bytearray();indices=[];count=0
    def cube(name,center,radii):
        nonlocal count
        joint,rest=positions[name]
        for axis in range(3):
            u=(axis+1)%3;v=(axis+2)%3
            for sign in (-1,1):
                normal=[0,0,0];normal[axis]=sign*32767
                base=count
                for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]:
                    point=list(center);point[axis]+=sign*radii[axis];point[u]+=a*radii[u];point[v]+=b*radii[v]
                    verts.extend(struct.pack("<fffhhhHHBBBBBBBB",*point,*normal,0 if a<0 else 65535,0 if b<0 else 65535,joint,0,0,0,255,0,0,0))
                    count+=1
                indices.extend([base,base+1,base+2,base,base+2,base+3] if sign>0 else [base,base+2,base+1,base,base+3,base+2])
    cube("Hips",(0,.93,0),(.13,.10,.08));cube("Spine2",(0,1.23,0),(.18,.20,.09))
    cube("Neck",(0,1.48,0),(.06,.06,.05));cube("Head",(0,1.64,0),(.085,.11,.08))
    for sign,label in ((-1,"Left"),(1,"Right")):
        cube(label+"Arm",(sign*.25,1.19,.02),(.08,.16,.055))
        cube(label+"ForeArm",(sign*.40,.91,.05),(.07,.15,.04))
        cube(label+"Hand",(sign*.48,.75,.125),(.048,.04,.095))
        cube(label+"UpLeg",(sign*.10,.72,0),(.075,.20,.075))
        cube(label+"Leg",(sign*.11,.31,0),(.055,.20,.055))
        cube(label+"Foot",(sign*.11,.055,.08),(.06,.045,.12))
    tex=jpeg()
    header=b"STAC4\r\n\0"+struct.pack("<HH",len(joints),1)
    for name,parent,pos in joints:
        b=name.encode("ascii")
        header+=struct.pack("<B",len(b))+b+struct.pack("<hfff",parent,*pos)
    # Original mask with all pixels visible, double-sided. Includes valid alpha to exercise STAC4 decode.
    alpha=bytes([255]*64)
    assert len(verts)==30*count
    return (header+struct.pack("<iiHHiiiBBHi",count,len(indices),8,8,len(tex),0,0,1,1,32768,len(alpha))
        +verts+struct.pack("<"+"H"*len(indices),*indices)+tex+alpha)

def write(root):
    root=root.resolve(strict=True);prefix="stl-neutral-load-"
    if not root.name.startswith(prefix) or uuid.UUID(hex=root.name[len(prefix):]).hex!=root.name[len(prefix):]:
        raise ValueError("wrong isolated fixture root")
    token=root/"neutral-fixture.txt"
    if root.is_symlink() or token.is_symlink() or token.read_bytes()!=b"STL_SYNTHETIC_NEUTRAL_ONLY_V1\n":
        raise ValueError("wrong synthetic marker")
    save=root/"Save"
    if save.exists() or save.is_symlink():raise ValueError("refuse any existing Save")
    avatar=save/"Avatar";avatar.mkdir(parents=True)
    with (avatar/"Presenter.studioactor").open("xb") as f:f.write(packet())
if __name__=="__main__":
    p=argparse.ArgumentParser(description=__doc__);p.add_argument("fixture_root",type=Path)
    write(p.parse_args().fixture_root)
