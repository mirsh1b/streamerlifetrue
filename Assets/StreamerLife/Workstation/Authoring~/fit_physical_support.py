"""Fit real equipment feet within the 110×46cm mat without touching the camera or cutting a cable.
Keyboard root moves 18mm toward screen; its existing CC0 source cable eases this displacement to zero at
the fixed tabletop harness socket. Both original LOD source meshes and their atlas materials are preserved.
"""
import numpy as np
import buildset as b
for slug,directory in [("mechanical-keyboard",b.ROOT/"Resources/Workstation"),("mechanical-keyboard-l1",b.ROOT/"Resources/WorkstationLod")]:
 b.RES=directory;components=[]
 for node,mi,v,n,uv,t in b.source(slug).parts:
  v=v.copy();n=n.copy()
  if node=="cable":
   q=np.clip((v[:,2]-.10)/.39,0.,1.);smooth=q*q*(3-2*q);v[:,2]-=.018*smooth
   n[:,2]/=1-.018*(6*q*(1-q))/.39;n/=np.maximum(np.linalg.norm(n,axis=1,keepdims=True),.00001)
  components.append((b.matname("mechanical-keyboard",mi),(v,n,uv,t)))
 b.write("Keyboard",components)
