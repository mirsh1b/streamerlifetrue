"""Optional *actual UI layout export*, not a photograph patched into the final frame.
Matches WorkstationRig.ScreenCenter and ComputerDesktop.BuildMonitor root size/offset."""
from math import sin,cos,radians
import bpy
from room_helpers import mesh_obj
def place_monitor_layout(path,desk=(.65,1.8,0)):
 angle=radians(3);w=.578;h=w*648/1152;verts=[]
 for x,y in [(-w/2,-h/2),(w/2,-h/2),(w/2,h/2),(-w/2,h/2)]:
  verts.append((desk[0]+x,desk[1]+.1135+sin(angle)*y-.0015*cos(angle),desk[2]+1.0282+cos(angle)*y+.0015*sin(angle)))
 ob=mesh_obj('Monitor canvas • CPU layout export',verts,[(0,1,2,3)]);uv=ob.data.uv_layers.new()
 for i,coords in enumerate([(0,0),(1,0),(1,1),(0,1)]):uv.data[i].uv=coords
 m=bpy.data.materials.new('Display / actual idle layout');m.use_nodes=True;nt=m.node_tree;image=nt.nodes.new('ShaderNodeTexImage');image.image=bpy.data.images.load(str(path),check_existing=True);image.image.colorspace_settings.name='sRGB';em=nt.nodes.new('ShaderNodeEmission');em.inputs['Strength'].default_value=1.22
 nt.links.new(image.outputs['Color'],em.inputs['Color']);nt.links.new(em.outputs[0],nt.nodes.get('Material Output').inputs['Surface']);ob.data.materials.append(m)
