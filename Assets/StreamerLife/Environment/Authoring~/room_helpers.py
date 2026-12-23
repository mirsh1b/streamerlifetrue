"""Blender authoring primitives. x,y,z arguments are Unity-space (x, height, depth)."""
import math,bpy
from mathutils import Vector,Matrix
from math import sin,cos,pi
def bpos(p):return Vector((p[0],p[2],p[1]))
PALETTE={
'Basket':('#ece2cc',.72,0),'Bowl':('#ffffff',.54,0),'Apple':('#ffffff',.37,0),'Note':('#ffffff',.86,0),

'OakFloor':('#ffffff',.54,0),'Plaster':('#fffdf7',.85,0),'Accent':('#a0b7ad',.88,0),
'Ceiling':('#eeeae0',.91,0),'Ivory':('#e2e4de',.47,0),'Trim':('#cfcec2',.60,0),
'Cabinet':('#616e66',.45,0),'Counter':('#b8b2a1',.58,0),'Wood':('#efe1d0',.46,0),
'Walnut':('#c7a687',.42,0),'Ink':('#303333',.46,0),'Black':('#26292a',.51,.05),
'Steel':('#aab0af',.27,.85),'Brass':('#a48a61',.39,.72),'Enamel':('#e5dfcb',.32,0),
'Tile':('#dedbd1',.25,0),'Grout':('#afafa4',.83,0),'Linen':('#eeebe3',.91,0),
'Rug':('#e9e2d4',.96,0),'RugBorder':('#635b51',.93,0),'RugYarn':('#8d8579',.94,0),
'Rust':('#ae634d',.79,0),'Paper':('#dfd5ba',.87,0),'Poster':('#ffffff',.8,0),
'BookCream':('#d0c7ac',.72,0),'BookOlive':('#79897a',.82,0),'BookWine':('#875c51',.79,0),
'Sofa':('#70837d',.79,0),'SofaLeg':('#302e2a',.50,0),'SofaFeet':('#a88e64',.36,.74),
'Plant':('#ffffff',.58,0),'Stove':('#ffffff',.54,.12),'StoveGlass':('#39464a',.19,.18),
'Pot':('#ffffff',.45,.20),'Kettle':('#ffffff',.41,.4),'Globe':('#ffffff',.42,.10),
'GlobeGlass':('#eee5d3',.31,0),'Console':('#ffffff',.58,0),
'Outlet':('#e1ded1',.50,0)
}
def srgb(c):
 i=int(c,16)/255;return i/12.92 if i<=.04045 else ((i+.055)/1.055)**2.4
def color(h):return tuple(srgb(h[i:i+2]) for i in [1,3,5])+(1,)
matlib={}
def mat(k):
 if k in matlib:return matlib[k]
 h,r,m=PALETTE[k];material=bpy.data.materials.new(k);material.diffuse_color=color(h);material.use_nodes=True
 nodes=material.node_tree.nodes;bs=nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=color(h);bs.inputs['Roughness'].default_value=r;bs.inputs['Metallic'].default_value=m
 if k in ['Linen','Sofa','Rug']:bs.inputs['Sheen Weight'].default_value=.26
 matlib[k]=material;return material
def tag(ob,zone,key,metric=0):
 ob['zone']=zone;ob['metric_uv']=metric;ob.data.materials.append(mat(key));return ob
def mesh_obj(n,verts,faces):
 me=bpy.data.meshes.new(n);me.from_pydata(verts,[],faces);me.update();o=bpy.data.objects.new(n,me);bpy.context.scene.collection.objects.link(o);return o
def box(zone,name,pos,size,key,b=.0,metric=0):
 h=Vector((size[0],size[2],size[1]))*.5;c=bpos(pos)
 v=[(c.x+x*h.x,c.y+y*h.y,c.z+z*h.z) for x,y,z in [(-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),(-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1)]]
 o=mesh_obj(name,v,[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]);tag(o,zone,key,metric or 1)
 if b:
  mod=o.modifiers.new('Machined edge','BEVEL');mod.width=b;mod.segments=3;mod.limit_method='ANGLE';mod.affect='EDGES';mod.harden_normals=True
  w=o.modifiers.new('Face weighted shading','WEIGHTED_NORMAL');w.keep_sharp=True
 return o
def tube(zone,name,points,rad,key,verts=12):
 # closed ring sweep of connected, rounded profile; end caps included.
 pts=[bpos(p) for p in points];out=[];faces=[]
 # A sharp welded return is two sections, not a backwards-folded ring of zero area.
 for j in range(1,len(pts)-1):
  a=(pts[j]-pts[j-1]).normalized();b=(pts[j+1]-pts[j]).normalized()
  if a.dot(b)<-.50:
   first=tube(zone,name+' leg',points[:j+1],rad,key,verts);tube(zone,name+' return',points[j:],rad,key,verts);return first
 previous=None
 for i,p in enumerate(pts):
  f=(pts[min(len(pts)-1,i+1)]-pts[max(i-1,0)]).normalized()
  ref=Vector((1,0,0)) if abs(f.x)<.90 else Vector((0,1,0))
  side=(previous-f*previous.dot(f)).normalized() if previous is not None and abs(previous.dot(f))<.998 else f.cross(ref).normalized();up=f.cross(side).normalized();previous=side
  for j in range(verts):out.append(p+rad*(cos(2*pi*j/verts)*side+sin(2*pi*j/verts)*up))
  if i:
   for j in range(verts):
    a=(i-1)*verts+j;b=(i-1)*verts+(j+1)%verts
    faces.append((a,b,b+verts,a+verts))
 faces+= [tuple(reversed(range(verts))),tuple(range((len(pts)-1)*verts,len(pts)*verts))]
 o=mesh_obj(name,out,faces);tag(o,zone,key,1)
 for p in o.data.polygons[:-2]:p.use_smooth=True
 return o
def scanned(path,zone,name,pos,rotation,scale=1,keys=None,remove=None):
 old=set(bpy.data.objects);bpy.ops.import_scene.gltf(filepath=str(path));new=set(bpy.data.objects)-old
 objects=[o for o in new if o.type=='MESH' and not(remove and remove(o.name))]
 if not objects:raise ValueError(name)
 points=[o.matrix_world@Vector(v) for o in objects for v in o.bound_box]
 lo=Vector(tuple(min(v[i] for v in points) for i in range(3)));hi=Vector(tuple(max(v[i] for v in points) for i in range(3)))
 anchor=Vector(((hi.x+lo.x)*.5,(hi.y+lo.y)*.5,lo.z))
 tr=Matrix.Translation(bpos(pos))@Matrix.Rotation(math.radians(rotation),4,'Z')@Matrix.Scale(scale,4)@Matrix.Translation(-anchor)
 keep={}
 for o in objects:
  oldtr=o.matrix_world.copy();o.parent=None;o.matrix_world=tr@oldtr
  for s in o.material_slots:
   original=s.material.name if s.material else '';s.material=mat(keys(original) if callable(keys) else keys)
  o['zone']=zone;o['metric_uv']=0;o.name=name+' / '+o.name;keep[o.name]=o
 for o in new-set(objects):bpy.data.objects.remove(o,do_unlink=True)
 print(name,'source dimensions m:',tuple(round(n,3) for n in hi-lo),'objects:',len(objects),flush=True);return keep
