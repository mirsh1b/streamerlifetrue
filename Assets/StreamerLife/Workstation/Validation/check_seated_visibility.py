"""Measure the physical panel, not a side product camera: conservative triangle raster at 1280×720, 121 phases.
Clips in homogeneous screen depth before projection. Only a strictly disjoint bounding box is discarded.
Only reads shipped geometry, authored seating pose, panel width/tilt and arm/cable registration.
"""
from pathlib import Path
import sys,math
import numpy as np
from PIL import Image,ImageDraw
R=Path(__file__).resolve().parents[1];sys.path.insert(0,str(R/'Authoring~'))
from preview_pose import Registration
reg=Registration(R/'Resources/Workstation');W,H=1280,720;phases=121;SA=np.array([0,1.205,-.765])
s=math.sin(math.radians(3));c=math.cos(math.radians(3))
right=np.array([1.,0,0]);up=np.array([0.,c,s]);forward=np.array([0.,-s,c])
center=np.array([0,1.0282,.1135])-forward*.0015 # game world canvas 1.5 mm in front of panel
def mask(keys,t,eye):
 plane=(center-eye)@forward;im=Image.new('1',(W,H));draw=ImageDraw.Draw(im);minDist=10.
 for k in keys:
  V,_,T=reg.world(k,t);dist=(V-eye)@forward
  # Skip triangles entirely beyond the screen or behind the actual seated eye.
  T=T[(dist[T].min(1)<=plane)&(dist[T].max(1)>.0001)]
  valid=dist>.0001;d=np.where(valid,dist,1);P=eye+(V-eye)*(plane/d)[:,None]-center
  X=P@right/.578+.5;Y=.5-P@up/.325125
  xx=X[T]; yy=Y[T]; xmin=xx.min(1);xmax=xx.max(1);ymin=yy.min(1);ymax=yy.max(1)
  gap=np.maximum.reduce([xmin-1,-xmax,ymin-1,-ymax,np.zeros_like(xmin)]);minDist=min(minDist,gap.min(initial=10.))
  targets=T[(xmin<1)&(xmax>0)&(ymin<1)&(ymax>0)]
  # Near-screen straddlers need clipping to the true canvas plane; do not mask pixels hidden behind the screen.
  for tri in targets:
   vv=V[tri];ds=dist[tri]
   for edge,side in [(plane,-1),(.0001,1)]:
    cut=[]
    for i in range(len(vv)):
     a,b=vv[i-1],vv[i];da,db=ds[i-1],ds[i];inside=(db-edge)*side>=0
     if inside!=((da-edge)*side>=0):cut.append(a+(b-a)*((edge-da)/(db-da)))
     if inside:cut.append(b)
    if len(cut)<3:break
    vv=np.array(cut);ds=(vv-eye)@forward
   else:
    uv=eye+(vv-eye)*(plane/ds)[:,None]-center
    xy=np.stack([(uv@right/.578+.5)*W,(.5-uv@up/.325125)*H],axis=1)
    draw.polygon([tuple(z)for z in xy],fill=1)
 return np.asarray(im),minDist
def run(pad):
 global center,reg
 center=np.array([0,1.0282+(.00305 if pad.startswith('mat_desk_') else 0),.1135])-forward*.0015
 reg=Registration(R/'Resources/Workstation',pad)
 for key,lead in [('OldMic','BudgetLead'),('StudioMic','StudioLead')]:
  data=[];margins=[]
  for t in np.linspace(0,1,phases):
   m,g=mask((key,lead),t,SA);data.append((m.sum(),m[H//8:7*H//8,W//8:7*W//8].sum()));margins.append(g)
  vals=np.array(data);pc=lambda x:round(float(100*x/(W*H)),6)
  print(pad,key,'parked',pc(vals[0,0]),'%, live',pc(vals[-1,0]),'%, max during transition',pc(vals[:,0].max()),'%, central px',vals[:,1].max(),'bounds gap',round(float(min(margins)),5))
  assert vals[:,0].max()==0,(key,'mic/cable masked physical display from actual SeatEye')
if __name__=='__main__':
 for pad in ('mat_starter','mat_small_ink','mat_desk_wave'):run(pad)
