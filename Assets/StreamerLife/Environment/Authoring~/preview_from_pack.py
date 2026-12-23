"""Decode the final Unity room mesh bytes directly for a renderer-independent per-pixel art review."""
from room_helpers import *
from pathlib import Path
import numpy as np,gzip,struct,json
def import_room(assets):
 bpy.ops.wm.read_factory_settings(use_empty=True)
 for group in json.loads((assets/'GeometryStats.txt').read_text()):
  data=gzip.decompress((assets/(group+'.bytes')).read_bytes());n=struct.unpack_from('<I',data,4)[0];offset=8
  for ai in range(n):
   count=data[offset];offset+=1;key=data[offset:offset+count].decode('ascii');offset+=count
   nv,ni=struct.unpack_from('<ii',data,offset);offset+=8
   v=np.frombuffer(data,dtype='<f4',count=nv*8,offset=offset).reshape(-1,8);offset+=nv*32
   ids=np.frombuffer(data,dtype='<i4',count=ni,offset=offset).reshape(-1,3)[:,[0,2,1]].astype('int32');offset+=ni*4
   pos=v[:,[0,2,1]].astype('float32');norm=v[:,[3,5,4]].astype('float32')
   mesh=bpy.data.meshes.new(group+'/'+key);mesh.vertices.add(nv);mesh.vertices.foreach_set('co',pos.ravel())
   mesh.loops.add(ni);mesh.loops.foreach_set('vertex_index',ids.ravel());nt=ni//3;mesh.polygons.add(nt)
   mesh.polygons.foreach_set('loop_start',np.arange(0,ni,3,dtype='int32'));mesh.polygons.foreach_set('use_smooth',np.ones(nt,dtype='bool'));mesh.update(calc_edges=True)
   uv=mesh.uv_layers.new();uv.data.foreach_set('uv',v[ids.ravel(),6:8].astype('float32').ravel())
   mesh.normals_split_custom_set_from_vertices(norm.tolist());mesh.materials.append(mat(key))
   obj=bpy.data.objects.new(group+' / '+key,mesh);bpy.context.scene.collection.objects.link(obj)
