"""Blender 4.3 artist-side reduction. Input is an embedded GLB selected by the developer.
blender -b -t 2 --disable-autoexec -P reduce_studio_glb.py -- source.glb reduced.glb
No third-party clips, camera, embedded scripts, marks, external URI or extra scene get exported.
"""
from pathlib import Path
import sys, json, struct
import bpy
src,dst=map(Path,sys.argv[sys.argv.index('--')+1:])
if src.resolve()==dst.resolve():raise ValueError("Choose a separate output.")
with src.open('rb') as f:
    hdr=f.read(20);magic,ver,n,j,t=struct.unpack('<4sIII4s',hdr)
    if magic!=b'glTF' or ver!=2 or n!=src.stat().st_size or n>48_000_000 or j>2_000_000 or t!=b'JSON':raise ValueError("Not a supported embedded GLB")
    doc=json.loads(f.read(j))
if any('uri' in item for kind in ('buffers','images') for item in doc.get(kind,[])):raise ValueError("Embedded-only input required")
if len(doc.get('skins',[]))!=1:raise ValueError("Expected one shared humanoid skeleton")
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=str(src.resolve()))
actors=[x for x in bpy.context.scene.objects if x.type=='ARMATURE']
assert len(actors)==1
arm=actors[0]
for o in bpy.context.scene.objects:
    if o.animation_data:o.animation_data_clear()
for pb in arm.pose.bones:pb.matrix_basis.identity()
arm.data.pose_position='REST'
meshes=[x for x in bpy.context.scene.objects if x.type=='MESH' and x.find_armature()==arm]
total=sum(len(x.data.polygons) for x in meshes)
for obj in meshes:
    bpy.context.view_layer.objects.active=obj
    if total>36000:
        m=obj.modifiers.new('Game topology','DECIMATE');m.ratio=max(.02,min(1,34000/total));m.use_collapse_triangulate=True
        obj.modifiers.move(obj.modifiers.find(m.name),0);bpy.ops.object.modifier_apply(modifier=m.name)
    print('Body part:',obj.name,len(obj.data.polygons))
arm.data.pose_position='POSE'
bpy.ops.object.select_all(action='DESELECT')
for o in [arm,*meshes]:o.select_set(True)
bpy.ops.export_scene.gltf(filepath=str(dst.resolve()),export_format='GLB',use_selection=True,export_animations=False,export_extras=False,export_cameras=False,export_lights=False,export_yup=True)
