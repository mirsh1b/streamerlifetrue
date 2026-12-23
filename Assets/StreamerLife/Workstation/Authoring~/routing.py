import buildset as b
from buildset import np,math
from scipy.interpolate import PchipInterpolator
p=b.TEX/'CableRubber.stmat';p.write_text('{"baseColor":[0.022,0.025,0.031,1],"metal":0,"smooth":0.31,"albedo":"","normal":"","mask":"","twoSided":false}\n')
routes=[
 # Match author-supplied keyboard and mouse strain relief. Both crests remain on desk until they drop behind the slab.
 ([(-.0352,.7422,.3431),(-.012,.745,.351),(.028,.725,.359),(.068,.58,.366),(.195,.374,.363),(.354,.332,.321),(.420,.318,.288),(.420,.318,.267)],.0026),
 ([(.3611,.7444,.3248),(.385,.744,.348),(.402,.733,.359),(.41,.672,.366),(.42,.506,.36),(.44,.353,.331),(.448,.326,.298),(.448,.326,.266)],.0021),
 ([(.048,.974,.209),(.055,.949,.215),(.066,.817,.22),(.070,.747,.248),(.10,.745,.34),(.141,.702,.361),(.202,.528,.367),(.315,.373,.358),(.431,.286,.313),(.473,.277,.28),(.473,.277,.266)],.0030),
 # Lamp lead out of foot, over back edge, clipped to rail, up to wall outlet behind desk.
 ([(-.58,.747,.241),(-.605,.744,.281),(-.614,.743,.341),(-.62,.712,.363),(-.579,.671,.371),(-.411,.661,.37),(-.266,.674,.41),(-.19,.67,.466)],.0025)
]
def segment(points,r):
 p=np.asarray(points);dist=np.concatenate([[0],np.cumsum(np.linalg.norm(p[1:]-p[:-1],axis=1))]);curve=PchipInterpolator(dist,p,axis=0);n=max(16,int(dist[-1]*95));pts=curve(np.linspace(0,dist[-1],n))
 norm=[];verts=[];uv=[];t=[];sides=10;pref=np.array([0.,1.,0.])
 for k,c in enumerate(pts):
  f=pts[min(n-1,k+1)]-pts[max(0,k-1)];f=f/np.linalg.norm(f);q=pref-np.dot(pref,f)*f
  if np.linalg.norm(q)<.05:q=np.cross([1,0,0],f)
  q/=np.linalg.norm(q);h=np.cross(f,q);pref=q
  for s in range(sides):
   a=math.tau*s/sides;pn=q*np.cos(a)+h*np.sin(a);verts.append(c+r*pn);norm.append(pn);uv.append((s/sides,k/(n-1)))
 for k in range(n-1):
  for s in range(sides):
   a=k*sides+s;bb=k*sides+(s+1)%sides;c=bb+sides;d=a+sides;t.extend([(a,bb,c),(a,c,d)])
 return np.array(verts),np.array(norm),np.array(uv),np.array(t)[:,::-1]
b.write('Harness',[('CableRubber',segment(pts,r)) for pts,r in routes])
