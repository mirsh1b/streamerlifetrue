"""Closed tailored blackout drapes, CPU-rendered and exported to the same static Unity meshes."""
from room_helpers import *
def append_panels():
 for side in range(2):
  verts=[];uvlist=[];faces=[];NX=96;NY=20;N=(NX+1)*(NY+1);direction=1 if side==0 else -1
  for back in range(2):
   for j in range(NY+1):
    for i in range(NX+1):
     q=i/NX;t=j/NY;fold=q*15*pi+.18*sin(q*pi)*t+.055*t
     # 13 cm centre overlap, track above header and hem 4 cm off floor prevent see-through.
     z=(.348 if side==0 else 2.652)+direction*(1.220*q+t*.007*q)
     # Leading panel sits 18 mm in front of the second, so the centre overlap cannot z-fight.
     x=(2.140 if side==0 else 2.158)+(.0242*(1+.12*t))*cos(fold)+.0065*t*sin(3.2*pi*q)+back*.0024
     y=2.528-2.485*t+.006*t*(.5+.5*cos(fold))+.005*sin(q*pi)*t
     verts.append(bpos((x,y,z)));uvlist.append((q*1.54/.271,(1-t)*2.485/.271))
   for j in range(NY):
    for i in range(NX):
     a=back*N+j*(NX+1)+i;b=a+1;c=a+NX+1;d=c+1
     faces.append((a,b,d,c) if (side==0)==(back==0) else (a,c,d,b))
  for i in range(NX):
   for a,b in [(i+1,i),(NY*(NX+1)+i,NY*(NX+1)+i+1)]:faces.append((a,b,b+N,a+N))
  for j in range(NY):
   for a,b in [(j*(NX+1),(j+1)*(NX+1)),((j+1)*(NX+1)+NX,j*(NX+1)+NX)]:faces.append((a,b,b+N,a+N))
  ob=mesh_obj('Closed blackout / '+('left' if side==0 else 'right'),verts,faces);tag(ob,'Blackout','Linen',0);uv=ob.data.uv_layers.new()
  for l in ob.data.loops:uv.data[l.index].uv=uvlist[l.vertex_index]
  for face in ob.data.polygons:face.use_smooth=True
 # Hotel-style side returns and concealed pelmet close sight lines from narrow approach angles.
 # The jamb returns are actual opaque thickness, not a sky overlay.
 for z in [.352,2.651]:
  box('Blackout','Blackout side return',(2.285,1.291,z),(.277,2.488,.009),'Linen',.002,.271)
 box('Blackout','Blackout pelmet',(2.284,2.534,1.500),(.276,.013,2.319),'Linen',.003,.271)
