"""Offline geometry check of shipped Cinema mount, not a Unity screenshot or performance result.
Requires existing NumPy authoring dependency; run with ordinary Python from any directory.
"""
from pathlib import Path
import re
import sys
import numpy as np

ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT/"Authoring~"))
from preview_pose import Registration, data

RES=ROOT/"Resources/Workstation"
text=(ROOT/"StudioDevices.cs").read_text(encoding="utf-8")
def point(name):
    match=re.search(r"\b"+name+r"=>new Vector3\(([^)]+)\)",text)
    assert match,name
    return np.array([float(v.strip().rstrip("f")) for v in match.group(1).split(",")])
mount=point("CinemaDeskMount")
framing=point("NeutralFramingPoint")
assert "desk?CinemaPlacement():" in text and "WideMatSupport=.00305f" in text,"runtime must use the tested mount/support"
# Require the exact standing model dimensions used by the conservative envelope.
# If the art source changes, recalibrate this proof; don't silently keep old bounds.
camera_source=(ROOT/"OriginalStudioCamera.cs").read_text(encoding="utf-8")
for token in ("y=cinema?.484f", "w=cinema?.062f", "h=cinema?.034f", "d=cinema?.020f",
              "lx=cinema?.007f", "depth=cinema?.032f", "new Vector3(lx,y,-d+.002f)",
              "opticalCenter=rim+Vector3.back*.0022f", "new Vector3(w+.012f,y-.035f,.012f)",
              "new Vector3(.008f,.013f,.012f)"):
    assert token in camera_source, "standing Cinema changed: "+token
# Actual OriginalStudioCamera.Create original dimensions: rear -> rim -> optical centre.
lens_offset=np.array([.007,.484,-.020+.002-.032-.0022])
lens=mount+lens_offset
old_lens=np.array([.330,.7401,.273])+lens_offset

# Genuine quantized source triangles, exact ray/triangle tests; no loose proxy mesh.
def ray_hit(triangles,origin,target):
    direction=np.asarray(target)-origin
    v0=triangles[:,0];e1=triangles[:,1]-v0;e2=triangles[:,2]-v0
    h=np.cross(direction,e2);det=np.einsum("ij,ij->i",e1,h)
    good=np.abs(det)>1e-12
    inv=np.divide(1,det,out=np.zeros_like(det),where=good)
    s=origin-v0;u=inv*np.einsum("ij,ij->i",s,h)
    q=np.cross(s,e1);v=inv*(q@direction);t=inv*np.einsum("ij,ij->i",e2,q)
    valid=good&(u>=0)&(v>=0)&(u+v<=1)&(t>1e-7)&(t<1-1e-7)
    if not valid.any():return None
    return origin+direction*np.min(t[valid])

# Conservative separating-axis triangle/AABB intersection, including a clearance margin.
def intersects(triangles,box,pad=0):
    lo,hi=box[0]-pad,box[1]+pad
    candidate=((triangles.max(1)>=lo)&(triangles.min(1)<=hi)).all(1)
    t=triangles[candidate]
    if len(t)==0:return False
    ext=(hi-lo)*.5;t=t-(lo+hi)*.5
    edges=np.roll(t,-1,axis=1)-t
    axes=[np.cross(edges[:,0],edges[:,1])]+[np.cross(edges[:,n],axis) for n in range(3) for axis in np.eye(3)]
    good=np.ones(len(t),dtype=bool)
    for axis in axes:
        projected=np.einsum("nki,ni->nk",t,axis);radius=np.abs(axis)@ext
        good&=(projected.min(1)<=radius)&(projected.max(1)>=-radius)
    return bool(good.any())

def clear_envelope(triangles,shapes,pad):
    # Broad-phase discard is conservative: only triangles disjoint from the
    # bounding box of every tested solid are removed before exact SAT.
    lo=np.min([b[0] for b in shapes],axis=0)-pad
    hi=np.max([b[1] for b in shapes],axis=0)+pad
    relevant=triangles[((triangles.max(1)>=lo)&(triangles.min(1)<=hi)).all(1)]
    return all(not intersects(relevant,b,pad) for b in shapes)

def box(lo,hi):return np.array([lo,hi])+mount
envelopes=[box([-.033,0,-.029],[.033,.009,.029]),
           box([-.009,.009,-.009],[.009,.450,.009]),
           box([-.062,.450,-.057],[.062,.518,.020])]
# Cable rods use small consecutive bounding boxes, not one enormous diagonal AABB.
for a,b in [([.062,.484,0],[.074,.449,.012]),([.074,.449,.012],[.008,.013,.012])]:
    line=np.linspace(a,b,max(2,int(np.linalg.norm(np.array(a)-b)/.015)+2))
    for u,v in zip(line[:-1],line[1:]):
        envelopes.append(box(np.minimum(u,v)-.0017,np.maximum(u,v)+.0017))

# Representative seated joints from the neutral public host. A future native test checks
# the actual live fitted landmarks too; no private actor is accessed here.
targets=[framing,[0,1.20,-.66],[0,1.31,-.72],[0,1.085,-.72],
         [-.166,.976,-.731],[.166,.976,-.731],
         [-.15,.799,-.208],[.299,.799,-.188],[-.245,.835,-.55],[.245,.835,-.55]]
checks=0
def check(ok,note):
    global checks
    assert ok,note
    checks+=1

for pad in ("mat_starter","mat_small_ink","mat_desk_wave"):
    reg=Registration(RES,pad)
    wide=pad.startswith("mat_desk_")
    # The new foot is fully on the wide cloth, fully on bare ash for small/starter.
    lift=np.array([0,.00305 if wide else 0,0])
    placed=mount+lift; placed_lens=lens+lift
    shapes=[b+lift for b in envelopes]
    if wide:
        v,_,tri=data(RES/"MousePadDesk.stmesh");v+=np.array([-.097,.74014,.028])
    elif pad.startswith("mat_small_"):
        v,_,tri=data(RES/"MousePadSmall.stmesh");v+=np.array([.315,.74014,-.112])
    else:v,_,tri=reg.world("MousePadStarter",0)
    mat_vertices,mat_triangles=v,tri
    if not wide:check(not intersects(v[tri],shapes[0],.002),"small mat remains away from camera foot: "+pad)
    desk,_,desk_triangles=reg.world("Desk",0)
    support=mat_vertices[mat_triangles] if wide else desk[desk_triangles]
    for angle in np.linspace(0,2*np.pi,17)[:-1]:
        x,z=placed[[0,2]]+[.031*np.cos(angle),.027*np.sin(angle)]
        hit=ray_hit(support,np.array([x,placed[1]+.02,z]),[x,placed[1]-.02,z])
        check(hit is not None and abs(hit[1]-placed[1])<.001,"camera foot has actual mat/desktop support: "+pad)
    for name in ("Monitor","Keyboard","Mouse","Headphones","StationSketch","Mug","Tower"):
        v,_,tri=reg.world(name,0)
        if wide and name in ("Monitor","Keyboard","Headphones","StationSketch"):v=v+[0,.00305,0]
        check(clear_envelope(v[tri],shapes,.003),"fitted camera envelope intersects actual "+name)
        if name=="Monitor":
            check(ray_hit(v[tri],old_lens,framing) is not None,"old lens obstruction reproduced on actual monitor")
            for target in targets:
                check(ray_hit(v[tri],placed_lens,target) is None,"actual monitor blocked proposed Cinema lens: "+str(target))
    for time in np.linspace(0,1,101):
        for name in ("OldMic","StudioMic","BudgetLead","StudioLead"):
            v,_,tri=reg.world(name,time)
            check(clear_envelope(v[tri],shapes,.005),
                f"actual {name} triangles crossed camera/clearance at {time:.2f}, {pad}")
    print(pad,"desktop support, real mesh rays and 101 mic/cable poses clear",flush=True)
print(f"PASS {checks} Cinema source-geometry checks; not a native Player image.")
