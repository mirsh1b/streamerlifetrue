"""Closed tailored blackout drapes, CPU-rendered and exported to the same static Unity meshes."""
from room_helpers import *
def append_panels():
 for side in range(2):
  verts=[];uvlist=[];faces=[];NX=96;NY=20;N=(NX+1)*(NY+1);direction=1 if side==0 else -1
  for back in range(2):
   for j in range(NY+1):
    for i in range(NX+1):
     q=i/NX;t=j/NY
     # Tailored header: shared overall pitch, but each panel carries a slight, different
     # gather and gravity relaxes the phase/height towards its weighted bottom hem.
     phase=.86*side
     fold=q*15*pi+.29*sin(2.4*pi*q+phase)+.17*sin(5.1*pi*q+.4*phase)
     fold+=t*(.33*sin(2.65*pi*q+phase)+.09*sin(4*pi*q))+.06*t
     z=(.348 if side==0 else 2.652)+direction*(1.220*q+t*.007*q)
     # Keep an actual centre overlap, rather than letting 50 mm pleats intersect inside
     # an 18 mm layer offset. Flatten the leading fabric edges as a sewn curtain lap does.
     u=max(0.,min(1.,(q-.765)/.106));lap=u*u*(3-2*u)
     g=.0219*(1+.18*t)*(.95+.105*sin(q*2.9*pi+phase))
     main=g*cos(fold)+t*(.0047*sin(3.2*pi*q+phase)+.0023*sin(6.6*pi*q+phase))
     flat=.0034*cos(fold)+.0011*t*sin(1.7*pi*q+phase)
     x=(2.140 if side==0 else 2.158)+(1-lap)*main+lap*flat+back*.0024
     y=2.528-2.485*t+.0085*t*t*(.5+.5*cos(fold))+.0045*sin(1.8*pi*q+.4*phase)*t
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
