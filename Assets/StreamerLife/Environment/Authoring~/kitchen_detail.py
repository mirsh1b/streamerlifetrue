"""The kitchen and desk-side still-life. No extra interactions or apartments."""
from room_helpers import *
def detail(cache):
 # One useful household basket on the archive cupboard's measured middle shelf.
 # The source surface top is at 1.248m, with ~26cm clear height and 42cm clear depth.
 scanned(cache/'wicker_basket_02/model.gltf','Cabinet','Storage basket',(-1.925,1.249,2.18),86,.82,'Basket')
 z='Kitchen'
 scanned(cache/'wooden_bowl_01/model.gltf',z,'Turned wooden bowl',(-.045,.871,-2.53),33,.94,'Bowl')
 scanned(cache/'food_apple_01/model.gltf',z,'Red apple',(-.088,.895,-2.526),27,.93,'Apple')
 scanned(cache/'food_apple_01/model.gltf',z,'Small red apple',(-.006,.898,-2.548),148,.82,'Apple')
 # A narrow towel folded over the sink cupboard pull. Its top follows the metal bar,
 # the longer near end has weighted pleats. Both draped ends are solid, not alpha cards.
 for back,drop in [(0,.269),(1,.148)]:
  verts=[];faces=[];NX=18;NY=12
  for j in range(NY+1):
   t=j/NY
   for i in range(NX+1):
    q=i/NX;x=.60+(q-.5)*(.136+.013*t)
    y=.765-t*drop+.006*t*sin(q*3.1*pi)
    zz=-2.181+(.009 if not back else -.009)+(.006+.005*t)*sin(q*6*pi+t*.42)+.005*t
    verts.append(bpos((x,y,zz)))
  for j in range(NY):
   for i in range(NX):
    a=j*(NX+1)+i;faces.append((a,a+NX+1,a+NX+2,a+1))
  ob=mesh_obj('Folded dish towel',verts,faces);tag(ob,z,'Linen',.271)
  for face in ob.data.polygons:face.use_smooth=True
  solid=ob.modifiers.new('Stitched double cloth','SOLIDIFY');solid.thickness=.002
 # A functional-looking cold-storage door in one undercounter bay, no shop/cooking scope.
 box(z,'Recessed appliance gasket',(1.217,.467,-2.211),(.594,.695,.018),'Ink',.005)
 box(z,'Enamel undercounter fridge',(1.217,.467,-2.193),(.585,.675,.029),'Enamel',.009)
 box(z,'Recessed fridge grip',(1.217,.739,-2.176),(.198,.024,.004),'Ink',.004)
 for j in range(5):box(z,'Refrigerator vent',(1.218,.133+j*.011,-2.175),(.415,.0038,.003),'Ink',.001)
 # Typed note is set into the room, not screen-space UI.
 v=[bpos(p) for p in [(1.029,1.359,2.788),(1.188,1.363,2.788),(1.184,1.556,2.789),(1.026,1.552,2.789)]]
 ob=mesh_obj('Desk prep note',v,[(0,1,2,3)]);tag(ob,'Living','Note',0);uv=ob.data.uv_layers.new()
 for j,p in enumerate([(0,0),(1,0),(1,1),(0,1)]):uv.data[j].uv=p
 box('Living','Masking tape',(1.113,1.557,2.784),(.075,.019,.002),'BookCream',.0006)
 # Socket face and switch rocker are near actual desk height instead of floating above it.
 box('Living','Workstation outlet',(.16,.315,2.783),(.161,.077,.028),'Ivory',.004)
 for xx in [.116,.20]:
  tube('Living','Socket recess',[(xx,.316,2.768),(xx,.316,2.763)],.022,'Trim',24)
  for dx in [-.009,.009]:tube('Living','Socket contact',[(xx+dx,.316,2.762),(xx+dx,.316,2.760)],.003,'Ink',12)
