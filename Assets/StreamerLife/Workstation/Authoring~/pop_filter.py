"""Woven two-sided pop-filter strands on the actual source frame."""
import numpy as np
def grille():
 # Replace the two continuous source pop-filter films with actual submillimetre woven threads.
 # Tensioned, slightly bowed mesh; empty space is geometric, so the real capsule/light can show through.
 v=[];n=[];u=[];t=[];R=.073
 for vertical in [True,False]:
  for lane in range(-39,40):
   q=lane*.00183
   full=np.sqrt(max(0,(R-.0004)**2-q*q));r=.000265
   if full<=.001:continue
   start=len(v)
   for k in range(7):
    an=-full+2*full*k/6
    for side in (-1,1):
     a,b0=(q+side*r,an) if vertical else (an,q+side*r)
     zz=-.645+.0015*(1-(a*a+b0*b0)/(R*R))+(.00010 if vertical else -.00010)
     v.append([a+.24,b0+.49,zz]);n.append([-.003*a/(R*R),-.003*b0/(R*R),-1]);u.append([.5+a/(2*R),.5+b0/(2*R)])
   for k in range(6):
    i=start+k*2
    if vertical:t.extend([(i,i+1,i+3),(i,i+3,i+2)])
    else:t.extend([(i,i+3,i+1),(i,i+2,i+3)])
 return np.asarray(v),np.array(n)/np.linalg.norm(n,axis=1)[:,None],np.array(u),np.array(t)
