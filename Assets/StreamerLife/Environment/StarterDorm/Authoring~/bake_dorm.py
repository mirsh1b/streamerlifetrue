"""Rebuild original-author geometry adapted for Streamer Life from the exact licensed GLB.
Usage: python bake_dorm.py warm_dorm_room.glb OUT. numpy required for offline authoring only.
Do not read or export any embedded source image or decal. New metric UVs for licensed finishes.
"""
import collections, gzip, hashlib, json, math, struct, sys
from pathlib import Path
import numpy as np

RAW_SHA = 'ec3c078fbca3876876440148a2ec3f851f537fe12126e60cbe59551b8ba4faa9'
G = collections.defaultdict(dict)
def norm(v):
    v=np.asarray(v,dtype=float); return v/max(1e-12,float(np.linalg.norm(v)))
def triangle(zone,mat,vertices,normals,tile):
    # Data in Unity coordinate units and outward winding, consistent with the APT1 loader.
    xyz=np.asarray(vertices); cr=np.cross(xyz[1]-xyz[0],xyz[2]-xyz[0])
    if np.linalg.norm(cr)<1e-9: return
    n=norm(cr); major=int(np.argmax(abs(n)))
    look,verts,faces=G[zone].setdefault(mat,({},[],[]))
    for p,nn in zip(xyz,normals):
        uv=p[[2,1] if major==0 else [0,2] if major==1 else [0,1]]/tile
        v=tuple(np.round(np.r_[p,norm(nn) if np.dot(nn,n)>.01 else n,uv],6))
        if v not in look: look[v]=len(verts);verts.append(v)
        faces.append(look[v])
def quad(zone,mat,p,tile=1.0):
    p=np.asarray(p); n=norm(np.cross(p[1]-p[0],p[2]-p[0]))
    for ix in ((0,1,2),(0,2,3)): triangle(zone,mat,p[list(ix)],[n]*3,tile)
def box(zone,mat,x,y,z,w,h,d,tile=1.0):
    p=np.array([[x+i*w/2,y+j*h/2,z+k*d/2] for i in [-1,1] for j in [-1,1] for k in [-1,1]])
    for face in ((0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)):quad(zone,mat,p[list(face)],tile)
def source(path):
    raw=Path(path).read_bytes()
    if hashlib.sha256(raw).hexdigest()!=RAW_SHA:raise ValueError('Expected licensed Warm Dorm Room GLB')
    l=struct.unpack_from('<I',raw,12)[0];j=json.loads(raw[20:20+l]);buf=raw[28+l:]
    def attr(i):
        a=j['accessors'][i];bv=j['bufferViews'][a['bufferView']]; dtype={5123:'<u2',5125:'<u4',5126:'<f4',5121:'u1'}[a['componentType']]
        width={'SCALAR':1,'VEC3':3}[a['type']];sz=np.dtype(dtype).itemsize
        return np.ndarray((a['count'],width),dtype,buf,bv.get('byteOffset',0)+a.get('byteOffset',0),strides=(bv.get('byteStride',sz*width),sz))
    def trs(o):
        if 'matrix' in o:return np.asarray(o['matrix']).reshape(4,4).T
        x,y,z,w=o.get('rotation',[0,0,0,1])
        R=np.array([[1-2*y*y-2*z*z,2*x*y-2*z*w,2*x*z+2*y*w],[2*x*y+2*z*w,1-2*x*x-2*z*z,2*y*z-2*x*w],[2*x*z-2*y*w,2*y*z+2*x*w,1-2*x*x-2*y*y]])
        m=np.eye(4);m[:3,:3]=R@np.diag(o.get('scale',[1.,1.,1.]));m[:3,3]=o.get('translation',[0.,0.,0.]);return m
    # Exact authored geometry, material assigned by semantic element and metric scale. No
    # original monitor or chair, brand decals, orphaned wall clutter or duplicate computer.
    select={}
    for indices,zone,mat,tile in [
        ([2],'Shell','Accent',1.6),([10],'Shell','Plaster',1.6),([77],'Shell','OakFloor',1.65),
        ([5,7,8],'Bed','Walnut',.74),([6],'Bed','Linen',.65),
        (range(37,45),'Wardrobe','Console',1.14),([65,68,69],'WritingDesk','Wood',.95),
        ([88,89,90,91,92,93,94],'Window','Trim',.65),([9,100,101,102],'Storage','BookCream',.55)]:
        for k in indices:select[k]=(zone,mat,tile)
    seen=set()
    def visit(i,parent):
        o=j['nodes'][i];m=parent@trs(o);num=o.get('mesh',-1)
        if num in select:
            seen.add(num);zone,mat,tile=select[num];a=m[:3,:3]
            for prim in j['meshes'][num]['primitives']:
                at=prim['attributes'];p=attr(at['POSITION'])@a.T+m[:3,3];p[:,1]-=.10
                n=attr(at['NORMAL'])@np.linalg.inv(a);ix=attr(prim['indices']).reshape(-1,3)
                if np.linalg.det(a)<0:ix=ix[:,[0,2,1]]
                if num in (42,44):
                    # Close both original swing doors, without replacing their mesh or scaling
                    # its thickness. The original display pose of #42 cut through our parcel
                    # shelf, #44 projected into a narrow walking aisle. Fit against cabinet
                    # width, leave a 4mm seam between the retained panels.
                    d=np.array((.84132176,.54053465) if num==42 else (-.11301859,.99359287))
                    d/=np.linalg.norm(d);basis=np.array(((d[1],-d[0]),d));xz=p[:,[0,2]]@basis.T
                    xz-=xz.min(axis=0);xz[:,0]+=1.147;xz[:,1]+=(1.358 if num==42 else .752)
                    p[:,[0,2]]=xz;n[:,[0,2]]=n[:,[0,2]]@basis.T
                for f in ix:triangle(zone,mat,p[f],n[f],tile)
        for c in o.get('children',[]):visit(c,m)
    for root in j['scenes'][j.get('scene',0)]['nodes']:visit(root,np.eye(4))
    if seen!=set(select):raise ValueError('Incomplete source selection')
def complete():
    box('Shell','Plaster',-2.,1.25,0,.2,2.5,4.2,1.60)
    # True doorway in new north wall. Frame/lintel cover the leaf, not a floating texture.
    for x,w in [(-1.45,1.30),(1.10,2.0)]:box('Shell','Plaster',x,1.25,2.0,w,2.5,.2,1.6)
    box('Shell','Plaster',-.35,2.315,2.0,.90,.37,.20,1.6)
    # Authored south/east walls finish at Y=2.4949. Overlap their top by 7 mm;
    # an exact 2.50 ceiling left a true grazing daylight slit.
    box('Shell','Ceiling',0,2.544,0,4.2,.112,4.2,1.6)
    for x in (-1.89,1.89):box('Shell','Walnut',x,.05,0,.026,.1,3.82)
    box('Shell','Walnut',0,.05,-1.89,3.82,.1,.026)
    for x,w in [(-1.356,1.09),(1.005,1.77)]:box('Shell','Walnut',x,.05,1.89,w,.1,.026)
    for x in [-.81,.11]:box('Entry','Trim',x,1.07,1.91,.062,2.14,.10)
    box('Entry','Trim',-.35,2.135,1.91,.984,.065,.101)
    box('Entry','Walnut',-.35,1.041,1.95,.859,2.082,.05,.97)
    box('Entry','Brass',-.02,.94,1.916,.048,.152,.02)
    box('Entry','Brass',-.072,.962,1.886,.14,.023,.039)
    # Short, opaque, pleated blackout above the actual writing surface. Curves and deep
    # overlapping side returns close the source casement from every inside angle.
    n=66;left=-.02;right=1.09;bottom=.775;top=2.16
    for k in range(n):
        def edge(i):
            t=i/n;fold=math.cos(t*math.tau*12);return left+(right-left)*t,-1.822+.044*fold,bottom+.011*fold
        x0,z0,y0=edge(k);x1,z1,y1=edge(k+1)
        a,b,c,d=(x0,y0,z0),(x1,y1,z1),(x1,top,z1),(x0,top,z0)
        quad('Blackout','Linen',[a,b,c,d],.72);quad('Blackout','Linen',[d,c,b,a],.72)
    for x in (left,right): box('Blackout','Linen',x,(top+bottom)/2,-1.869,.016,top-bottom,.205,.72)
    box('Window','Steel',.535,2.185,-1.847,1.29,.035,.042)
    # Fitted blanket with a hanging foot and soft directional creases; the pillow
    # has an actual gusset and seam, not a box painted white.
    # Measured textile top on the retained source mattress: Y=.534476 m; previous
    # low ripples crossed it and revealed large amoeba-shaped patches in both renders.
    # Top, hanging sides and foot are separate contiguous strips: do not drape down
    # inside the mattress perimeter. Slightly asymmetric creases break symmetry.
    def cover(c,r):
        u,v=c/16,r/24
        xx=-1.307+1.041*u;zz=-1.19+1.575*v
        yy=.561+.007*math.sin(v*12+u*5)+.006*math.cos(v*23-u*4)
        yy+=.013*math.exp(-((v-.07)/.048)**2)*(1+.2*math.sin(u*9))
        return (xx,yy,zz)
    for row in range(24):
        for col in range(16):
            quad('Bedding','Rug',[cover(col,row),cover(col,row+1),cover(col+1,row+1),cover(col+1,row)],.72)
    for c,ex in ((0,-1),(16,1)):
        for r in range(24):
            def hem(j):
                x,y,z=cover(c,j);return (x+ex*(.010+.003*math.cos(j*.9)),y-.11-.012*math.sin(.41*j+c*.19),z)
            side=[cover(c,r),hem(r),hem(r+1),cover(c,r+1)]
            quad('Bedding','Rug',side if c==0 else side[::-1],.72)
    for c in range(16):
        def foot(j):
            x,y,z=cover(j,24);return (x,y-.12+.008*math.cos(j*.71),z+.014)
        quad('Bedding','Rug',[cover(c,24),foot(c),foot(c+1),cover(c+1,24)],.72)
    for layer in range(5):
        for i in range(32):
            def pillow(r,i):
                a=i/32*math.tau;radius=(.10,.68,.99,1,.92,.09)[r]
                def curve(q):return math.copysign(abs(q)**.58,q)
                x=-.79+.385*radius*curve(math.cos(a));z=-1.49+.231*radius*curve(math.sin(a))
                h=(.670,.657,.609,.589,.566,.534)[r]-.015*math.cos(a*3)*radius**3
                return x,h,z
            quad('Bedding','Linen',[pillow(layer,i),pillow(layer,i+1),pillow(layer+1,i+1),pillow(layer+1,i)],.61)
    # Cap the small pillow rings; display only, never physical player collision.
    for side in [0,5]:
        for i in range(0,32,2):
            pts=[(-.79,.670 if side==0 else .534,-1.49),pillow(side,i+2),pillow(side,i+1),pillow(side,i)]
            quad('Bedding','Linen',pts if side==0 else pts[::-1],.61)
    # A real parcel surface beside (not in) the entry path, a compact coat rail and an
    # opal ceiling fixture. None adds a table lamp, a view outside or a second PC.
    box('Entry','Wood',.61,.73,1.66,.65,.042,.40,.85)
    for i in [-1,1]:
        box('Entry','Steel',.61+i*.24,.62,1.84,.026,.22,.045)
        box('Entry','Steel',.61+i*.24,.702,1.69,.026,.030,.32)
    box('CeilingLight','Enamel',0,2.474,-.08,.52,.05,.22)
    box('CeilingLight','GlobeGlass',0,2.439,-.08,.48,.042,.18)
    # Basic built-ins for the necessities system: real hollow cavity, independent door
    # group and food shelf. Store hinge geometry in its group-local coordinates at runtime.
    x,y,z=-1.61,0,1.35
    box('FridgeBody','Enamel',x,.41,z-.248,.52,.82,.036)
    box('FridgeBody','Enamel',x,.41,z+.248,.52,.82,.036)
    box('FridgeBody','Enamel',x-.244,.41,z,.032,.82,.469)
    for h in (.065,.795):box('FridgeBody','Enamel',x,h,z,.52,.051,.49)
    for h in (.32,.55):box('FridgeBody','Ivory',x+.005,h,z,.43,.021,.459)
    # Door is baked relative to hinge (+X opens out, hinge is at the south end).
    box('FridgeDoor','Enamel',.030,.431,.255,.054,.733,.518)
    box('FridgeDoor','Trim',.066,.60,.432,.031,.18,.035)
    box('FridgeDoor','Black',-.005,.431,.255,.014,.696,.482)
    box('FridgeDoor','Ivory',-.033,.32,.255,.054,.025,.40)
    # Fixed, currently closed door; actual rotation and food remain input/needs-owned.
def write(out):
    out.mkdir(parents=True,exist_ok=True)
    stats={}
    for zone,mats in sorted(G.items()):
        data=bytearray(b'APT1'+struct.pack('<i',len(mats)));counts=[0,0]
        for key,(_,verts,ix) in sorted(mats.items()):
            nm=key.encode('ascii');data+=struct.pack('<B',len(nm))+nm+struct.pack('<ii',len(verts),len(ix))
            data+=np.asarray(verts,dtype='<f4').tobytes();data+=np.asarray(ix,dtype='<i4').tobytes()
            counts[0]+=len(verts);counts[1]+=len(ix)//3
        gz=bytearray(gzip.compress(data,compresslevel=7,mtime=0));gz[9]=255
        (out/(zone+'.bytes')).write_bytes(gz);stats[zone]=counts
    print(json.dumps(stats,indent=2))
if __name__=='__main__':
    source(sys.argv[1]);complete();write(Path(sys.argv[2]))
