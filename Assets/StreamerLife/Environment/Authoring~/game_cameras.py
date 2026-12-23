"""Gameplay-derived lens presets; still DCC previews, not Unity captures."""
import math
from mathutils import Vector
def preset(view, aspect, pixel_height, screen_lift=0.):
 if view=='game-entry':
  eye=Vector((-1.10,1.65,-2.05));yaw=math.radians(24)
  gaze=Vector((math.sin(yaw),0,math.cos(yaw)));fov=64
 else:
  eye=Vector((.65,1.205,1.035));centre=Vector((.65,1.0282+screen_lift,1.9135))-eye
  rotation=math.radians(3);half_x=Vector((.578*.5,0,0))
  half_y=Vector((0,math.cos(rotation),math.sin(rotation)))*(.578*.5/(16/9))
  gaze=((centre+half_y).normalized()+(centre-half_y).normalized()).normalized()
  right=Vector((0,1,0)).cross(gaze).normalized();up=gaze.cross(right)
  width=min(.92,.90*(16/9)/aspect);height=min(.90,.92*aspect/(16/9));slopes=[]
  for x in (-1,1):
   for y in (-1,1):
    p=centre+x*half_x+y*half_y;z=p.dot(gaze)
    slopes.extend([abs(p.dot(right))/(z*aspect*width),abs(p.dot(up))/(z*height)])
  focus=max(16,min(66,math.degrees(2*math.atan(min(slopes)*.99))))
  if view=='game-seat-focus':fov=focus
  else:
   # Mirrors MonitorViewport.CalculatePhysical: includes all 4 display corners in real 3D.
   height_target=.74-.14*max(0,min(1,(pixel_height-720)/360));width_target=.83
   slope=0.
   for x in (-1,1):
    for y in (-1,1):
     p=centre+x*half_x+y*half_y;z=p.dot(gaze)
     slope=max(slope,abs(p.dot(right))/(z*aspect*width_target),abs(p.dot(up))/(z*height_target))
   fov=max(focus,max(24,min(82,math.degrees(2*math.atan(slope)))))
 print(f'Matched game lens: {view}, vertical FOV {fov:.4f}°, aspect {aspect:.5f}; offline Cycles preview only.')
 return tuple(eye),tuple(eye+gaze),36/(2*aspect*math.tan(math.radians(fov/2)))
