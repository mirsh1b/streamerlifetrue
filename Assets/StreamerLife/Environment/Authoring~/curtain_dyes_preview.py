"""Scope the DCC equivalent of the Unity property block to the Blackout mesh only."""
from pathlib import Path
import bpy,json
from room_helpers import PALETTE,color
class CurtainDyeView:
 def __init__(self,assets):
  self.assets=assets;self.catalog=json.loads((assets/'CurtainPalette.txt').read_text())
  src=bpy.data.materials.get('Linen');self.m=src.copy();self.m.name='Blackout fabric only / local DCC material'
  n=0
  for obj in bpy.context.scene.objects:
   if obj.type!='MESH' or not (obj.name.startswith('Blackout / ') or obj.get('zone')=='Blackout'):continue
   for slot in obj.material_slots:
    if slot.material==src:slot.material=self.m;n+=1
  if not n:raise ValueError('No real black-out meshes could be bound')
  self.mix=next(n for n in self.m.node_tree.nodes if n.bl_idname=='ShaderNodeMixRGB' and n.inputs[1].is_linked)
  self.tex=self.mix.inputs[1].links[0].from_node
 def apply(self,i):
  if i not in range(6):raise ValueError('Curtain finish must be in [0,5]')
  ch=self.catalog['choices'][i];src=self.catalog['map'] if i else 'Linen_Color'
  im=bpy.data.images.load(str(self.assets/(src+'.jpg')),check_existing=True);im.colorspace_settings.name='sRGB'
  self.tex.image=im;self.mix.inputs[2].default_value=color(ch['tint'] if i else PALETTE['Linen'][0])
