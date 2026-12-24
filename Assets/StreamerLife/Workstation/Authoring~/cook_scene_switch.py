"""Original wired three-key scene controller. Dimensions in metres, game coordinate axes."""
import os, math
os.environ.setdefault("STL_ASSET_CACHE", ".")
import buildset as b
import numpy as np
from collections import defaultdict
b.RES=b.ROOT/'Resources/Workstation/Gear'
parts=defaultdict(list)
def ring(w,d,r,y,dx=0,dz=0):
    p=[]
    for cx,cz,start in [(w/2-r,d/2-r,0),(-w/2+r,d/2-r,90),(-w/2+r,-d/2+r,180),(w/2-r,-d/2+r,270)]:
        for i in range(5):
            a=math.radians(start+i*22.5)
            p.append([dx+cx+r*math.cos(a),y,dz+cz+r*math.sin(a)])
    return p
def quad(material,face):
    v=np.array(face,dtype=float);n=np.cross(v[1]-v[0],v[2]-v[0]);n/=np.linalg.norm(n)
    # b.write reverses incoming winding for the convention of its source meshes.
    tris=np.array([(0,j+1,j) for j in range(1,len(face)-1)],int)
    return parts[material].append((v,np.tile(n,(len(v),1)),np.zeros((len(v),2)),tris))
def section(mat,rings):
    for a,c in zip(rings,rings[1:]):
        for i in range(len(a)):
            j=(i+1)%len(a); quad(mat,[a[i],c[i],c[j],a[j]])
    # convex round rectangle top: fan from center (not a rounded corner vertex)
    top=rings[-1];base=rings[0]
    for shape,reverse in [(top,True),(base,False)]:
        center=np.mean(shape,axis=0)
        for i in range(len(shape)):
            tri=[center,shape[i],shape[(i+1)%len(shape)]]
            quad(mat,list(reversed(tri)) if reverse else tri)
section('CaseABS',[ring(.093,.055,.006,.001),ring(.099,.060,.007,.004),ring(.099,.060,.007,.016),ring(.095,.056,.006,.018)])
for i,x in enumerate([-.029,0,.029]):
    section('CaseRubber',[ring(.022,.021,.003,.018,x),ring(.021,.020,.003,.023,x),ring(.018,.017,.002,.024,x)])
    # Recessed-style silk marks render as a play triangle, pause bars, or chat bubble.
    h=.0241
    if i==0:quad('DeliveryLabel',[[x-.003,h,-.004],[x-.003,h,.004],[x+.004,h,0]])
    else:
        runs=[(-.002,0,.0016,.007),(.002,0,.0016,.007)] if i==1 else [(0,.001,.009,.005),(-.002,-.002,.003,.003)]
        for xo,zo,w,d in runs:
            quad('DeliveryLabel',[[x+xo-w/2,h,zo-d/2],[x+xo-w/2,h,zo+d/2],[x+xo+w/2,h,zo+d/2],[x+xo+w/2,h,zo-d/2]])
# Recessed USB socket and cable plug at the back.
section('SocketMetal',[ring(.010,.008,.001,.005,0,.030),ring(.010,.008,.001,.010,0,.030)])
section('CableRubber',[ring(.013,.014,.002,.004,0,.038),ring(.013,.014,.002,.012,0,.038)])
b.write('SceneController',[(m,data) for m,ds in parts.items() for data in ds])
