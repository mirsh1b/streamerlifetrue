"""Refine two sparse 192-triangle zigzags on the CC0 arm after close-up review.
The supplied mic, active capsule, clamp, suspension, bars and their original UVs are retained.
Original coiled piano wire, captive cross-pins and folded metal tabs close the two visible hardware gaps.
"""
import numpy as np, math,json
import buildset as b
from pop_filter import grille
O=np.array([.45,.74,.35]);steel='SpringHardware'
# Actual mounting faces, and two real tension-member endpoints measured on the author-supplied lower/upper arms.
PAIRS=[
 (1,np.array([.4485,.9166,.3046]),np.array([.5026,1.0697,.2266]),np.array([.4546,.9031,.2847]),np.array([.5093,1.0549,.2018])),
 (2,np.array([.5876,1.1966,.0720]),np.array([.6549,1.1629,-.0916]),np.array([.5815,1.1733,.0769]),np.array([.6472,1.1347,-.0890]))]
def one(x):return x/max(1e-10,np.linalg.norm(x))
def tube(path,rad,sides=8):
 path=np.array(path);n=len(path);v=[];nn=[];uv=[];t=[]
 tang=np.gradient(path,axis=0);q=np.array([.83,0,.55])
 for i,p in enumerate(path):
  f=one(tang[i]);r=q-np.dot(q,f)*f
  if np.linalg.norm(r)<.06:r=np.cross([0,1,0],f)
  q=one(r);h=np.cross(f,q)
  for j in range(sides):
   a=math.tau*j/sides;z=q*math.cos(a)+h*math.sin(a);v.append(p+rad*z-O);nn.append(z);uv.append((j/sides,i/(n-1)))
 for i in range(n-1):
  for j in range(sides):
   x=i*sides+j;y=i*sides+(j+1)%sides;t.extend([(x,y+sides,y),(x,x+sides,y+sides)])
 # close both wire ends. Source conversion reverses winding, use the same handedness as the sidewalls.
 tri=np.array(t,dtype=int);return (np.array(v),np.array(nn),np.array(uv),tri)
def clip(a,b0,axis):
 # A folded saddle captures the short pin, anchored through the physical rail rather than hanging in air.
 ab=one(b0-a);w=one(axis-np.dot(ab,axis)*ab)*.0028
 rows=[a+ab*.002,(a+b0)*.5+ab*.0007,b0-ab*.001];pieces=[]
 for sign in (-1,1):
  pieces.append(tube(np.array(rows)+w*sign,.0015,8))
 pieces.append(tube([b0-w*2.15,b0+w*2.15],.0020,12))
 pieces.append(tube([b0-w*2.15,b0-w*1.72],.0032,14));pieces.append(tube([b0+w*1.72,b0+w*2.15],.0032,14))
 return pieces
def springs():
 for joint,A,B,railA,railB in PAIRS:
  d=one(B-A);az=np.array([.832,0,.555]);az=one(az-np.dot(az,d)*d);other=one(np.cross(d,az))
  # Deliberately show individual coils and round cross-sections at a grazing angle; no baked opaque zigzag card.
  turns=25;R=.0049;start=A+d*.014;end=B-d*.014;t=np.linspace(0,1,turns*13+1);theta=turns*math.tau*t
  coil=start+(end-start)*t[:,None]+R*(np.cos(theta)[:,None]*az+np.sin(theta)[:,None]*other)
  pieces=[tube(coil,.00084,7)]
  for contact,edge,rail,forward in [(A,coil[0],railA,d),(B,coil[-1],railB,-d)]:
   r=.00315;u=np.linspace(0,1,21);angle=np.radians(30+295*u)
   eye=contact+r*(np.cos(angle)[:,None]*forward+np.sin(angle)[:,None]*other)
   pieces.extend([tube(eye,.00086,7),tube([eye[-1],(eye[-1]+edge)/2+az*.001,edge],.00086,7)])
   pieces.extend(clip(rail,contact,az))
  for geo in pieces:yield joint,geo
def assemble():
 s='microphone-set';parts=[i for i in range(60,107)if i not in (69,75)]
 items=list(b.geom(s,parts,b.tr(center=O)));items.append(('microphone-set_microphone_set_pop',grille()))
 items.extend((steel,geo)for joint,geo in springs());(b.TEX/(steel+'.stmat')).write_text(json.dumps(dict(baseColor=[.135,.145,.154,1],metal=.78,smooth=.44,albedo='',normal='',mask='',twoSided=False),separators=(',',':'))+'\n');b.write('StudioMic',items)
if __name__=='__main__':assemble()
