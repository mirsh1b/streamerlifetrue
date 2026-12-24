"""Offline Blender utility. Pinned public CC0 sports competitor, not the user avatar.
blender -b -t 2 --disable-autoexec -P Tools/ContourArt/reduce_rival.py -- source.glb TEMP
"""
import bpy, hashlib, sys
from pathlib import Path
source,out=map(Path,sys.argv[sys.argv.index('--')+1:]);out.mkdir(parents=True,exist_ok=True)
assert hashlib.sha256(source.read_bytes()).hexdigest()=='fd28741177f5dda9942aa444b3035d11d07d80f7b70044445ececb1586d98d5f'
for level,tri in enumerate((4900,1340)):
    bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.gltf(filepath=str(source.resolve()))
    rig,=[o for o in bpy.context.scene.objects if o.type=='ARMATURE']; obj,=[o for o in bpy.context.scene.objects if o.type=='MESH' and o.find_armature()==rig]
    for o in bpy.context.scene.objects:
        if o.animation_data:o.animation_data_clear()
    for p in rig.pose.bones:p.matrix_basis.identity()
    rig.data.pose_position='REST'
    bpy.context.view_layer.objects.active=obj;d=obj.modifiers.new('Arena silhouette','DECIMATE');d.ratio=tri/len(obj.data.polygons);d.use_collapse_triangulate=True
    obj.modifiers.move(obj.modifiers.find(d.name),0);bpy.ops.object.modifier_apply(modifier=d.name)
    rig.data.pose_position='POSE';bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True);rig.select_set(True)
    dst=out/('rival-lod%d.glb'%level)
    bpy.ops.export_scene.gltf(filepath=str(dst.resolve()),export_format='GLB',use_selection=True,export_animations=False,export_extras=False,export_cameras=False,export_lights=False,export_yup=True)
    print('Rival LOD',level,len(obj.data.polygons))
