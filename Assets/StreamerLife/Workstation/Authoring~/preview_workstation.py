"""Read the same byte-quantized game meshes/materials and layout as Unity. Blender B=(Ux,Uz,Uy).
Usage: import sys;sys.path.insert(0,'/path/to/Workstation/Authoring~');from preview_workstation import import_workstation
import_workstation((0.65,1.8,0), upgraded=False)
"""
from pathlib import Path
import math, json, struct, gzip
import bpy, numpy as np
from mathutils import Matrix,Vector,Euler
ROOT=Path(__file__).resolve().parents[1]
S=ROOT/'Surfaces'; D=ROOT/'Resources/Workstation'
def material(key):
 old=bpy.data.materials.get('STL/'+key)
 if old:return old
 directory=S if (S/(key+'.stmat')).exists() else D/'Mats';desc=json.loads((directory/(key+'.stmat')).read_text());m=bpy.data.materials.new('STL/'+key);m.use_nodes=True;nt=m.node_tree;bs=nt.nodes.get('Principled BSDF')
 bs.inputs['Base Color'].default_value=tuple(desc['baseColor']);bs.inputs['Metallic'].default_value=desc['metal'];bs.inputs['Roughness'].default_value=1-desc['smooth']
 def image(name,noncolor=False):
  node=nt.nodes.new('ShaderNodeTexImage');im=bpy.data.images.load(str(directory/name),check_existing=True);im.colorspace_settings.name='Non-Color' if noncolor else 'sRGB';node.image=im
  return node
 if desc['albedo']:nt.links.new(image(desc['albedo']).outputs['Color'],bs.inputs['Base Color'])
 if desc['normal']:
  norm=nt.nodes.new('ShaderNodeNormalMap'); norm.inputs['Strength'].default_value=1.0;nt.links.new(image(desc['normal'],True).outputs['Color'],norm.inputs['Color']);nt.links.new(norm.outputs['Normal'],bs.inputs['Normal'])
 if desc['mask']:
  mask=image(desc['mask'],True);mask.image.alpha_mode='CHANNEL_PACKED'
  split=nt.nodes.new('ShaderNodeSeparateColor');nt.links.new(mask.outputs['Color'],split.inputs['Color']); nt.links.new(split.outputs['Red'],bs.inputs['Metallic'])
  inv=nt.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1.;nt.links.new(mask.outputs['Alpha'],inv.inputs[1]);nt.links.new(inv.outputs[0],bs.inputs['Roughness'])
 return m

def loadmesh(key):
 raw=gzip.decompress((D/(key+'.stmesh')).read_bytes());off=4;assert raw[:4]==b'STW1'
 def num():
  nonlocal off;n=struct.unpack_from('<i',raw,off)[0];off+=4;return n
 def array(t,count):
  nonlocal off;a=np.frombuffer(raw,t,count,off);off+=a.nbytes;return a
 mats=[];pall=[];nall=[];uvall=[];facesall=[];mids=[];offset=0
 for er in range(num()):
  l=num();mat=raw[off:off+l].decode();off+=l;mats.append(material(mat));nv=num();ni=num();scale=array('<f4',10)
  pos=array('<u2',nv*3).astype(float).reshape(-1,3)/65535*scale[3:6]+scale[:3]
  norm=array('<i2',nv*3).astype(float).reshape(-1,3)/32767.
  uv=array('<u2',nv*2).astype(float).reshape(-1,2)/65535*scale[8:10]+scale[6:8]
  tri=array('<u2',ni).astype(int).reshape(-1,3)[:,[0,2,1]]+offset
  pall.append(pos[:,[0,2,1]]);nall.append(norm[:,[0,2,1]]);uvall.append(uv);facesall.append(tri);mids.extend([er]*(ni//3));offset+=nv
 assert len(raw)==off
 P=np.concatenate(pall);T=np.concatenate(facesall);uv=np.concatenate(uvall);N=np.concatenate(nall);m=bpy.data.meshes.new(key);m.from_pydata(P.tolist(),[],T.tolist());m.update()
 for mat in mats:m.materials.append(mat)
 m.polygons.foreach_set('material_index',mids);m.polygons.foreach_set('use_smooth',[True]*len(m.polygons));m.normals_split_custom_set_from_vertices(N.tolist())
 uvl=m.uv_layers.new(name='SourceUV');loopid=np.empty(len(m.loops),dtype=np.int32);m.loops.foreach_get('vertex_index',loopid);uvl.data.foreach_set('uv',np.asarray(uv[loopid],dtype=np.float32).reshape(-1));m.update();return m

def import_workstation(anchor=(.65,1.8,0.),upgraded=False,mic_pose=0.,desk_finish=0,mousepad="mat_starter"):
 from preview_pose import Registration,preview_finish
 reg=Registration(D,mousepad) if mic_pose or mousepad!="mat_starter" else None
 styles=json.loads((D/'DeskFinishes.json').read_text())['styles'] if desk_finish else None
 base=bpy.data.objects.new('Workstation [game-source, metres]',None);bpy.context.scene.collection.objects.link(base);base.location=anchor
 for spec in json.loads((D/'Placement.json').read_text())['objects']:
  spec=dict(spec);name=spec['name'];wide=mousepad.startswith('mat_desk_');compact=mousepad.startswith('mat_small_')
  if wide and name in ('Monitor','Keyboard','Headphones','StationSketch'):spec['p']=[spec['p'][0],spec['p'][1]+.00305,spec['p'][2]]
  if name=='MousePadStarter' and (wide or compact):
   name='MousePadDesk' if wide else 'MousePadSmall'
   spec['p']=[-.097,.74014,.028] if wide else [.315,.74014,-.112]
  if name in (('OldMic','BudgetLead') if upgraded else ('StudioMic','StudioLead')):continue
  obj=bpy.data.objects.new(name,loadmesh(name));bpy.context.scene.collection.objects.link(obj);obj.parent=base;x,y,z=spec['p'];obj.location=x,z,y
  x,y,z=spec['s'];obj.scale=x,z,y
  # layout stores Unity yaw in degrees. Rotation around +Unity Y has opposite sign around Blender +Z.
  assert spec['r'][0]==0 and spec['r'][2]==0;obj.rotation_euler.z=-math.radians(spec['r'][1])
  if reg and name in ('StudioMic','StudioLead','OldMic','BudgetLead'):
   from preview_pose import apply,vec
   V,N,T=reg.world(name,mic_pose);inverse=np.linalg.inv(reg.rest(name));v=apply(inverse,V)[:,[0,2,1]];n=vec(inverse,N)[:,[0,2,1]]
   obj.data.vertices.foreach_set('co',np.asarray(v,dtype=np.float32).reshape(-1));obj.data.normals_split_custom_set_from_vertices(n.tolist());obj.data.update()
  if name in ('MousePadSmall','MousePadDesk'):obj.data.materials[1]=material(mousepad)
  if styles and name=='Desk':
   for i,mat in enumerate(obj.data.materials):
    if mat.name=='STL/AshDesktop':obj.data.materials[i]=preview_finish(mat,styles,desk_finish)
 return base
