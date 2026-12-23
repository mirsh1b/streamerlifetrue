"""Build the studio's definitive Blender geometry and its Unity-oriented packed mesh resources.
Usage: blender -b -P assemble_art.py -- <verified-cache> <ApartmentArt-resource-dir> <optional .blend>"""
import sys,os,struct,gzip,json,collections
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent));from furnish_studio import *
CACHE,OUT,*rest=[Path(t).resolve() for t in sys.argv[sys.argv.index('--')+1:]]
bpy.ops.wm.read_factory_settings(use_empty=True)
shell();entry();window();kitchenette();life()
def choose_sofa(s):
 s=s.lower();return 'SofaLeg' if 'leg' in s else 'SofaFeet' if 'feet' in s else 'Sofa'
scanned(CACHE/'sofa.glb','Sofa','Velvet two-seater',(-1.842,.016,.28),90,1,choose_sofa)
scanned(CACHE/'plant/plant.gltf','WindowPlant','Haworthia',(2.293,.925,2.095),32,1,'Plant',lambda k:'ground' in k.lower())
scanned(CACHE/'electric_stove/model.gltf','Cooking','Electric hotplate & oven',(1.817,.002,-2.445),180,1,lambda s:'StoveGlass' if 'glass' in s else 'Stove')
scanned(CACHE/'pot_enamel_01/model.gltf','Cooking','Enamel pot',(1.695,.861,-2.549),13,.93,'Pot')
scanned(CACHE/'vintage_electric_kettle/model.gltf','Cooking','Electric kettle',(1.241,.871,-2.491),-34,.85,lambda s:'StoveGlass' if 'glass' in s else 'Kettle')
scanned(CACHE/'modern_ceiling_lamp_01/model.gltf','CeilingLight','Kitchen pendant',(.89,2.155,-1.272),0,.55,lambda s:'GlobeGlass' if 'glass' in s or 'globe' in s else 'Globe')
scanned(CACHE/'drawer_cabinet/model.gltf','Cabinet','Archive cupboard',(-1.934,0,2.253),90,.86,'Console')
# Distant facade: true geometric parallax beyond the opening, not a viewport decal or explorable level.
z='Courtyard'
for k,(xx,zz,width,top) in enumerate([(18,2,14,6.2),(24,-11,11,7.7),(27,13,9,8.2)]):
 box(z,'Distant courtyard block',(xx,top-5.7,zz),(.50,11.4,width),'Facade' if k!=1 else 'FacadeDark')
 for j in range(4):
  yy=top-.96-j*2.52
  for i in range(int(width/2.5)):
   cz=zz-width/2+1.25+i*2.5;box(z,'Inward reveal',(xx-.265,yy,cz),(.055,1.56,1.22),'FacadeDark')
   col='DistantWarm' if (i+j*3+k)%7==1 else 'DistantWindow'
   box(z,'Courtyard window',(xx-.3,yy,cz),(.028,1.39,1.08),col)
   box(z,'Distant sash',(xx-.317,yy,cz+.11),(.024,1.42,.045),'Ivory')
   box(z,'Distant drip ledge',(xx-.345,yy-.736,cz),(.175,.07,1.27),'FacadeDark')
  if j%2==0:
   cz=zz-width*.22;box(z,'Cantilever',(xx-.705,yy-.84,cz),(.92,.13,2.05),'FacadeDark')
   box(z,'Balcony front screen',(xx-1.11,yy-.33,cz),(.065,.90,2.03),'FacadeDark')
   for dz in [-.98,.98]:box(z,'Balcony return',(xx-.72,yy-.35,cz+dz),(.77,.87,.049),'FacadeDark')
# Bake evaluated meshes into per-zone batches for stable handedness/scale independent of ModelImporter settings.
# FBX/GLTF are not required in the player; optional source scene and script permit reconstruction externally.
def submit_mesh():
 bpy.context.view_layer.update();dg=bpy.context.evaluated_depsgraph_get();batches={}
 for ob in sorted(bpy.context.scene.objects,key=lambda o:o.name):
  if ob.type!='MESH' or not ob.get('zone'):continue
  ev=ob.evaluated_get(dg);mesh=ev.to_mesh();mesh.calc_loop_triangles()
  tr=ev.matrix_world;nt=tr.to_3x3().inverted_safe().transposed();uv_layer=mesh.uv_layers.active;metric=ob['metric_uv']; zone=ob['zone']
  for tri in mesh.loop_triangles:
   key=mesh.materials[tri.material_index].name;group=batches.setdefault(zone,{}).setdefault(key,({},[],[]));vi=[]
   corners=[tr@mesh.vertices[mesh.loops[ix].vertex_index].co for ix in tri.loops]
   face_cross=(corners[1]-corners[0]).cross(corners[2]-corners[0])
   if face_cross.length_squared < 1e-20:continue
   pn=face_cross.normalized()
   for idx in tri.loops:
    loop=mesh.loops[idx];bp=tr@mesh.vertices[loop.vertex_index].co;bn=(nt@mesh.corner_normals[idx].vector).normalized()
    if bn.length_squared<.25:bn=pn.copy()
    if metric:
     if abs(pn.z)>max(abs(pn.x),abs(pn.y)):u,v=bp.x/metric,bp.y/metric
     elif abs(pn.x)>abs(pn.y):u,v=bp.y/metric,bp.z/metric
     else:u,v=bp.x/metric,bp.z/metric
    elif uv_layer:u,v=uv_layer.data[idx].uv
    else:u,v=0,0
    comps=tuple(round(float(x),6) for x in (bp.x,bp.z,bp.y,bn.x,bn.z,bn.y,u,v));lut,verts,inds=group
    if comps not in lut:lut[comps]=len(verts);verts.append(comps)
    vi.append(lut[comps])
   group[2].extend((vi[0],vi[2],vi[1]))
  ev.to_mesh_clear()
 stats={}
 for zone,mats in sorted(batches.items()):
  raw=bytearray(b'APT1'+struct.pack('<i',len(mats)));vt=tt=0
  for key,(_,verts,inds) in sorted(mats.items()):
   name=key.encode('ascii');raw.extend(struct.pack('<B',len(name))+name+struct.pack('<ii',len(verts),len(inds)))
   for vertex in verts:raw.extend(struct.pack('<8f',*vertex))
   raw.extend(struct.pack('<'+'I'*len(inds),*inds));vt+=len(verts);tt+=len(inds)//3
  (OUT/(zone+'.bytes')).write_bytes(gzip.compress(bytes(raw),compresslevel=7,mtime=0));stats[zone]={'vertices':vt,'triangles':tt,'materials':len(mats)}
 (OUT/'GeometryStats.txt').write_text(json.dumps(stats,indent=2)+'\n');print('Studio mesh stats:',stats,flush=True)
submit_mesh()
if rest:
 # Preserve faithful UVs for CPU art review, including the metric projection used in Unity.
 for ob in list(bpy.context.scene.objects):
  if ob.type!='MESH' or not ob.get('metric_uv'):continue
  bpy.context.view_layer.objects.active=ob
  for m in list(ob.modifiers):bpy.ops.object.modifier_apply(modifier=m.name)
  uv=ob.data.uv_layers.active or ob.data.uv_layers.new();size=ob['metric_uv']
  for face in ob.data.polygons:
   n=face.normal
   for idx in face.loop_indices:
    p=ob.matrix_world@ob.data.vertices[ob.data.loops[idx].vertex_index].co
    uv.data[idx].uv=(p.x/size,p.y/size) if abs(n.z)>max(abs(n.x),abs(n.y)) else (p.y/size,p.z/size) if abs(n.x)>abs(n.y) else (p.x/size,p.z/size)
 bpy.ops.wm.save_as_mainfile(filepath=str(rest[0]))
