"""Art direction, architectural dimensions & prop positions. Coordinates in metres, Y up."""
from room_helpers import *
def shell():
 z='Shell'
 box(z,'Engineered oak floor',(0,-.045,0),(4.94,.09,5.74),'OakFloor',.003,1.7)
 box(z,'Ceiling plaster',(0,2.733,0),(5.07,.106,5.87),'Ceiling',0,2.2)
 box(z,'North accent wall',(0,1.34,2.885),(4.97,2.68,.17),'Accent',.002,3)
 box(z,'West painted wall',(-2.482,1.34,0),(.164,2.68,5.85),'Plaster',0,3)
 # The opening is a real hole in a thick wall; no opaque plane or sun-leaking window cutout trick.
 for n,cy,cz,dy,dz in [('Sill wall',.455,1.50,.91,1.90),('Window header',2.52,1.5,.32,1.90),('Kitchen side',1.34,-1.125,2.68,3.35),('Corner return',1.34,2.625,2.68,.35)]:
  box(z,n,(2.495,cy,cz),(.19,dy,dz),'Plaster',0,3)
 for l,r in [(-2.50,-1.60),(-.60,2.50)]:box(z,'South partition',((l+r)/2,1.34,-2.886),(r-l,2.68,.172),'Plaster',0,3)
 box(z,'Entry lintel',(-1.10,2.41,-2.886),(1,.54,.172),'Plaster',0,3)
 for n,p,s in [('North',(0,.058,2.792),(4.8,.116,.017)),('West',(-2.392,.058,0),(.017,.116,5.6)),('East',(2.392,.058,0),(.017,.116,5.6)),('South L',(-2.05,.058,-2.792),(.70,.116,.017)),('South R',(.93,.058,-2.792),(2.94,.116,.017))]:box(z,'Skirting / '+n,p,s,'Trim',.004)
def entry():
 z='Entry'
 box(z,'Pressed interior entry panel',(-1.10,1.07,-2.826),(.927,2.105,.075),'Walnut',.011)
 for x in [-1.588,-.612]:box(z,'Oak jamb',(x,1.078,-2.78),(.074,2.155,.054),'Wood',.005)
 box(z,'Head casing',(-1.10,2.161,-2.780),(1.05,.07,.054),'Wood',.005)
 box(z,'Threshold',(-1.10,.009,-2.78),(.983,.018,.13),'Steel',.003)
 for yy in [.54,1.48]:
  box(z,'Milled panel edge',(-1.10,yy,-2.784),(.722,.749,.018),'Wood',.007)
  box(z,'Inset walnut',(-1.10,yy,-2.769),(.680,.705,.012),'Walnut',.005)
 box(z,'Latch backplate',(-.754,1.025,-2.756),(.036,.16,.012),'Brass',.006)
 tube(z,'Brushed lock barrel',[(-.754,.985,-2.761),(-.754,.985,-2.737)],.013,'Steel',18)
 tube(z,'Door lever',[(-.754,1.055,-2.752),(-.754,1.055,-2.704),(-.763,1.055,-2.69),(-.869,1.052,-2.687)],.011,'Brass',16)
 tube(z,'Peephole',[(-1.10,1.53,-2.77),(-1.10,1.53,-2.751)],.009,'Brass',16)
 # Entry light switch, below shoulder height and on the latch side.
 box(z,'Physical light switch surround',(-.403,1.03,-2.780),(.084,.084,.032),'Ivory',.004)
 box(z,'Rocker, chamfered',(-.403,1.03,-2.753),(.055,.058,.022),'Trim',.003)
 # A narrow split-level shoe console, built to hold the parcel at exactly 0.76m.
 box(z,'Entry console top',(-2.085,.744,-1.85),(.53,.032,.91),'Wood',.009,1.7)
 for zz in [-2.27,-1.43]:
  for xx in [-2.318,-1.852]:box(z,'Entry frame',(xx,.369,zz),(.029,.738,.029),'Ink',.003)
 for yy in [.19,.33]:
  box(z,'Shoe shelf',(-2.085,yy,-1.85),(.49,.019,.86),'Walnut',.004)
 # Slim rail, brass pegs and linen loop occupy the wall, not the walking route.
 box(z,'Coat rail',(-2.374,1.63,-1.84),(.042,.083,.77),'Wood',.006)
 for zz in [-2.12,-1.84,-1.56]:tube(z,'Entry hook',[(-2.35,1.64,zz),(-2.29,1.64,zz),(-2.28,1.659,zz)],.009,'Brass')
def window():
 z='Window'
 for y in [.940,2.329]:box(z,'PVC casing horizontal',(2.427,y,1.50),(.105,.058,1.90),'Ivory',.005)
 for zz in [.581,1.617,2.419]:box(z,'PVC casement stile',(2.425,1.633,zz),(.109,1.394,.062),'Ivory',.005)
 # Dark rubber perimeter makes the glazing visible without a translucent fog sheet.
 for l,r in [(.616,1.582),(1.652,2.383)]:
  for y in [.979,2.289]:box(z,'Glazing bead',(2.438,y,(l+r)/2),(.026,.013,r-l),'Ink',.002)
  for zz in [l,r]:box(z,'Glazing bead',(2.438,1.634,zz),(.026,1.32,.014),'Ink',.002)
 box(z,'Deep bullnose sill',(2.321,.903,1.5),(.339,.042,2.036),'Ivory',.009)
 box(z,'Window handle rose',(2.355,1.55,1.622),(.020,.070,.027),'Ivory',.003)
 tube(z,'Window handle',[(2.35,1.56,1.622),(2.313,1.56,1.622),(2.305,1.553,1.622),(2.305,1.474,1.622)],.009,'Ivory',12)
 # Standard pressed panel radiator with rolled flutes and an open convection grille.
 box(z,'Radiator body',(2.306,.49,1.49),(.124,.50,1.32),'Ivory',.015)
 for i in range(32):
  box(z,'Radiator pressed flutes',(2.238,.48,.883+i*.039),(.016,.43,.018),'Ivory',.007)
  box(z,'Convection slots',(2.304,.741,.875+i*.040),(.079,.003,.018),'Ink',.001)
 for zz in [.795,2.182]:
  tube(z,'Radiator service pipe',[(2.32,.39,zz),(2.32,.21,zz),(2.36,.18,zz),(2.39,.18,zz)],.013,'Ivory')
 tube(z,'Curtain rail',[(2.241,2.47,.36),(2.241,2.47,2.67)],.014,'Steel',18)
 # Tailored, parted linen drapes with gravity folds and a slight hem flare. Keep the daylight aperture open.
 for i,(l,r) in enumerate([(.38,.66),(2.33,2.61)]):
  verts=[];faces=[];nx=40;ny=14
  for j in range(ny+1):
   t=j/ny
   for k in range(nx+1):
    q=k/nx;zz=l+(r-l)*q+(q-.5)*t*.11;xx=2.232+(.026+.014*t)*sin(q*9*pi+t*.42)+.007*t*cos(3*q*pi);yy=2.445-t*2.15+.009*t*sin(9*q*pi)
    verts.append(bpos((xx,yy,zz)))
  for j in range(ny):
   for k in range(nx):
    a=j*(nx+1)+k;faces.append((a,a+nx+1,a+nx+2,a+1))
  ob=mesh_obj('Parted linen, '+str(i),verts,faces);tag(ob,z,'Linen',1)
  for p in ob.data.polygons:p.use_smooth=True
  solid=ob.modifiers.new('Physical hem','SOLIDIFY');solid.thickness=.0025
  for k in range(6):
   zz=l+(r-l)*k/5
   tube(z,'Curtain tape loop',[(2.232,2.445,zz),(2.239,2.47,zz),(2.25,2.448,zz)],.003,'Linen',7)
def kitchenette():
 z='Kitchen'
 # South stretch: 60cm modules with separate face gaps, low plinth and reveal at worktop.
 for l,r in [(-.30,.30),(.30,.9),(.9,1.53)]:
  cx=(l+r)/2;box(z,'Base carcass',(cx,.46,-2.516),(r-l-.004,.73,.508),'Cabinet',.004)
  box(z,'Plinth',(cx,.058,-2.53),(r-l,.115,.427),'Ink',.003)
  box(z,'Leaf',(cx,.467,-2.232),(r-l-.012,.694,.029),'Cabinet',.006)
  tube(z,'Recess pull',[(cx-.083,.756,-2.210),(cx-.083,.756,-2.181),(cx+.083,.756,-2.181),(cx+.083,.756,-2.210)],.006,'Brass')
 # Lipped working surface left/between/behind/front of real sink excavation. No countertop through basin.
 for l,r in [(-.33,.30),(.78,1.552)]:
  box(z,'Counter',((l+r)/2,.847,-2.502),(r-l,.047,.592),'Counter',.006)
 for a,b in [(-2.798,-2.708),(-2.323,-2.206)]:box(z,'Counter in front/behind sink',(.54,.847,(a+b)/2),(.48,.047,b-a),'Counter',.004)
 box(z,'Basin interior base',(.540,.722,-2.511),(.466,.01,.375),'Steel',.004)
 for x in [.307,.773]:box(z,'Basin side',(x,.785,-2.511),(.011,.13,.382),'Steel',.005)
 for zz in [-2.707,-2.321]:box(z,'Basin end',(.54,.785,zz),(.475,.13,.010),'Steel',.004)
 for x in [.299,.781]:box(z,'Rolled sink lip',(x,.873,-2.51),(.015,.006,.405),'Steel',.0025)
 for zz in [-2.708,-2.313]:box(z,'Rolled sink lip',(.54,.873,zz),(.497,.006,.014),'Steel',.0025)
 tube(z,'Drain ring',[(.54,.724,-2.50),(.54,.729,-2.50)],.021,'Ink',18)
 tube(z,'Brushed mixer neck',[(.55,.873,-2.751),(.55,1.061,-2.751),(.55,1.097,-2.733),(.55,1.111,-2.70),(.55,1.108,-2.62),(.55,1.091,-2.594),(.55,1.065,-2.594)],.012,'Steel',20)
 tube(z,'Single lever',[(.567,.917,-2.74),(.614,.927,-2.74),(.634,.937,-2.74)],.006,'Steel')
 box(z,'Tile bedding',(.877,1.179,-2.789),(2.36,.623,.021),'Grout')
 for i in range(11):
  for j in range(4):
   x=-.31+i*.238+(.119 if j%2 else 0);l=max(-.302,x);r=min(2.061,x+.235)
   if r>l:box(z,'Satin ceramic subway',((r+l)/2,.947+j*.152,-2.772),(r-l,.149,.015),'Tile',.0024)
 for x in [.0,.63,1.26]:
  box(z,'Upper cupboard',(x,1.824,-2.624),(.622,.643,.347),'Ivory',.006)
  box(z,'Inset door',(x,1.816,-2.437),(.612,.621,.024),'Ivory',.004)
 for x in [1.035,-.145]:
  box(z,'Socket plate',(x,1.092,-2.747),(.081,.081,.013),'Outlet',.005)
  for dx in [-.010,.010]:tube(z,'Socket pin',[(x+dx,1.092,-2.738),(x+dx,1.092,-2.732)],.0028,'Ink')
def life():
 z='Living'
 box(z,'Flatwoven rug',(-1.20,.006,.26),(1.45,.012,2.25),'Rug',.005)
 for x in [-1.895,-.505]:box(z,'Bound rug edge',(x,.0128,.26),(.027,.002,2.18),'RugBorder',.0006)
 for zz in [-.822,1.342]:
  box(z,'Woven border',(-1.20,.013,zz),(1.40,.002,.051),'RugBorder',.0007)
  for i in range(42):tube(z,'Fringe',[(-1.878+i*.033,.007,zz+(.038 if zz>0 else -.038)),(-1.878+i*.033+.005*sin(i),.004,zz+(.084 if zz>0 else -.084))],.0024,'RugYarn',5)
 # Original small gallery print, non-reflective frame and paper ground, native UVs for the image.
 box(z,'Archive frame',(.40,1.83,2.765),(.62,.85,.045),'Walnut',.005)
 box(z,'Warm passe-partout',(.40,1.83,2.739),(.575,.806,.004),'Paper')
 v=[bpos(p) for p in [(.157,1.479,2.735),(.643,1.479,2.735),(.643,2.181,2.735),(.157,2.181,2.735)]]
 ob=mesh_obj('Signal composition / 01',v,[(0,1,2,3)]);tag(ob,z,'Poster',0);uv=ob.data.uv_layers.new()
 for j,p in enumerate([(0,0),(1,0),(1,1),(0,1)]):uv.data[j].uv=p
 # Shallow shelf on accent wall away from workstation and one finely detailed switch plate.
 box(z,'Wall shelf',(-1.27,1.18,2.657),(1.03,.026,.26),'Wood',.004)
 for x in [-1.63,-.92]:tube(z,'Shelf support',[(x,1.02,2.785),(x,1.158,2.58),(x,1.16,2.755)],.010,'Ink')
 for i in range(7):
  w=.026+(i%3)*.008;h=.175+(i%4)*.021;zz=2.633+(i%2)*.012;x=-1.67+i*.048
  box(z,'Cloth book cover',(x,1.194+h*.5,zz),(w,h,.145),['BookOlive','BookCream','BookWine'][i%3],.002)
  box(z,'Paper block',(x,1.194+h+.001,zz+.002),(w-.004,.0015,.133),'Paper')
