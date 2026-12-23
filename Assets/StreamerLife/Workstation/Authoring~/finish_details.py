"""Small integration details not present in the source assemblies: real device contact, power and physical packing label."""
import numpy as np,math,json
from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
import buildset as b
from routing import segment
from scipy.spatial.transform import Rotation
def surf(name,color,metal,smooth):
 (b.TEX/(name+'.stmat')).write_text(json.dumps(dict(baseColor=[*color,1],metal=metal,smooth=smooth,albedo='',normal='',mask='',twoSided=False),separators=(',',':'))+'\n')
surf('SocketShell',[.042,.044,.047],0,.43);surf('SocketMetal',[.23,.24,.25],.82,.38);surf('CordDark',[.014,.016,.018],0,.34)
def block(c,size,bev,sub=4):
 # Analytic bevelled box with rounded-edge normals, no duplicate overlapping source meshes.
 rad=min(bev,*[v/2 for v in size]);h=np.asarray(size)*.5
 v=[];ns=[];uv=[];tt=[]
 for axis in (0,1,2):
  u=(axis+1)%3;w=(axis+2)%3
  for sign in (-1,1):
   start=len(v);us=np.unique(np.r_[np.linspace(-h[u],-h[u]+rad,sub),np.linspace(h[u]-rad,h[u],sub)]);ws=np.unique(np.r_[np.linspace(-h[w],-h[w]+rad,sub),np.linspace(h[w]-rad,h[w],sub)])
   for sy in ws:
    for sx in us:
     a=np.zeros(3);a[axis]=sign*h[axis];a[u]=sx;a[w]=sy;inner=np.clip(a,-h+rad,h-rad);n=a-inner;n/=np.linalg.norm(n);v.append(np.asarray(c)+inner+n*rad);ns.append(n);uv.append((sx/size[u]+.5,sy/size[w]+.5))
   for j in range(len(ws)-1):
    for i in range(len(us)-1):
     p=start+j*len(us)+i;q=p+1;r=q+len(us);s=p+len(us);faces=[(p,q,r),(p,r,s)]
     tt.extend([tuple(reversed(f)) for f in faces] if sign>0 else faces)
 return np.asarray(v),np.asarray(ns),np.asarray(uv),np.asarray(tt)
h=[]
def rod(pts,r=.0025,mat='CordDark'):h.append((mat,segment(pts,r)))
def box(c,sz,r,mat='SocketShell'):h.append((mat,block(c,sz,r)))
def usb(x,y,z):
 box((x,y,z+.004),(.015,.008,.013),.0014,'SocketMetal');box((x,y,z+.016),(.017,.010,.025),.0025)
for x,y in [(.420,.318),(.448,.326),(.473,.277),(.491,.303)]:usb(x,y,.267)
# Monitor's power/data leave its rear panel and loop through the cable race at the desk lip.
rod([(-.0352,.7422,.3431),(-.012,.745,.351),(.028,.725,.359),(.068,.58,.366),(.195,.374,.363),(.354,.332,.321),(.420,.318,.288),(.420,.318,.284)],.0026)
rod([(.3611,.7444,.3248),(.385,.744,.348),(.402,.733,.359),(.41,.672,.366),(.42,.506,.36),(.44,.353,.331),(.448,.326,.298),(.448,.326,.284)],.0021)
rod([(.048,.974,.209),(.055,.949,.215),(.066,.817,.22),(.070,.747,.248),(.10,.745,.34),(.141,.702,.361),(.202,.528,.367),(.315,.373,.358),(.431,.286,.313),(.473,.277,.280)],.0030)
box((.048,.974,.204),(.028,.015,.022),.0027)
# Real under-desk extension strip (bolted to rear beam). No floating cable ends.
box((-.19,.676,.324),(.188,.039,.037),.005)
for x in [-.246,-.192,-.138]:
 box((x,.674,.344),(.039,.030,.004),.003,'CordDark')
 for dx in [-.007,.007]:box((x+dx,.674,.347),(.004,.004,.002),.001,'SocketShell')
box((-.246,.674,.353),(.033,.022,.021),.003)
rod([(-.58,.747,.241),(-.605,.744,.281),(-.614,.743,.341),(-.62,.712,.363),(-.579,.671,.371),(-.411,.661,.37),(-.29,.666,.366),(-.246,.674,.360)],.0025)
# PC mains lead into power strip; monitor secondary supply lead clipped to the same race.
box((.475,.1,.280),(.026,.019,.018),.003)
rod([(.475,.10,.291),(.475,.094,.315),(.44,.115,.35),(.25,.275,.357),(.065,.558,.369),(-.06,.665,.37),(-.138,.674,.357)],.0036)
box((-.138,.674,.354),(.03,.022,.020),.003)
b.write('Harness',h);h=[]
# Each microphone carries its own plugged-in cable. Shared trunk ends match rear PC USB.
old=[[.555,.966,.151],[.551,.943,.171],[.53,.843,.167],[.524,.757,.156],[.515,.745,.198],[.542,.746,.335],[.55,.717,.362],[.535,.466,.354],[.491,.303,.288]]
rod(old,.0021);box(tuple(old[0]),(.007,.012,.015),.0018)
b.write('BudgetLead',h);h=[]
new=[[.40,1.052,-.165],[.399,1.025,-.163],[.423,1.012,-.13],[.494,1.082,.04],[.527,1.152,.125],[.598,1.019,.238],[.63,.842,.318],[.64,.772,.339],[.641,.717,.367],[.59,.48,.369],[.491,.303,.288]]
rod(new,.0031);box(tuple(new[0]),(.014,.025,.014),.003,'SocketMetal')
b.write('StudioLead',h);h=[]
# A die-cut printed slip lies on the actual curved lid. No personal data, tracking IDs or logos.
s='cardboard-boxes';assembled=list(b.geom(s,[0],b.tr(scale=.62)));v,n,uv,t=assembled[0][1]
horizontal=t[(v[t][:,:,1].max(1)>.23)&(np.mean(n[t],axis=1)[:,1]>.6)]
def sample(x,z):
 for face in horizontal:
  vv=v[face];X=vv[:,[0,2]];A=np.column_stack([X[1]-X[0],X[2]-X[0]])
  det=np.linalg.det(A)
  if abs(det)<1e-12:continue
  p=np.linalg.solve(A,np.array([x,z])-X[0])
  if min(p)>=-.0005 and p.sum()<=1.0005:return vv[0,1]+p[0]*(vv[1,1]-vv[0,1])+p[1]*(vv[2,1]-vv[0,1])+.0004
 return .249
texture=Image.new('RGB',(512,300),(211,204,182));d=ImageDraw.Draw(texture)
def font(size,bold=False):return ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans'+('-Bold'if bold else '')+'.ttf',size)
d.rectangle((14,13,499,288),outline=(52,53,44),width=2)
d.rectangle((25,23,488,75),fill=(66,72,67));d.text((36,31),'ПОСЫЛКА  /  ТЕХНИКА',font=font(26,True),fill=(239,232,206))
d.text((28,93),'СТУДИЙНЫЙ МИКРОФОН',font=font(26,True),fill=(43,42,38))
d.text((29,138),'Комплект: микрофон, держатель, кабель',font=font(17),fill=(66,62,54))
d.line((28,181,483,181),fill=(77,74,60),width=2);d.text((29,192),'01 / НЕ БРОСАТЬ',font=font(20,True),fill=(65,61,51))
for i,ww in enumerate([1,3,2,1,1,4,2,3,1,1,4,1,2,2,1,3,2,1,3,1]):d.rectangle((30+7*i,232,30+7*i+ww,272),fill=(49,48,44))
d.text((289,229),'АККУРАТНО   ↑',font=font(19),fill=(64,61,51));texture.save(b.TEX/'delivery_slip_albedo.jpg',quality=95,subsampling=0,optimize=True)
(b.TEX/'DeliveryLabel.stmat').write_text('{"baseColor":[1,1,1,1],"metal":0,"smooth":0.19,"albedo":"delivery_slip_albedo.jpg","normal":"","mask":"","twoSided":false}\n')
W=8;H=5;pp=[];nn=[];uu=[];ii=[];yaw=math.radians(-7)
for j in range(H):
 for i in range(W):
  u=i/(W-1);w=j/(H-1);xx=(u-.5)*.150;zz=(w-.5)*.088;x=-.032+xx*math.cos(yaw)-zz*math.sin(yaw);z=.008+xx*math.sin(yaw)+zz*math.cos(yaw)
  pp.append([x,sample(x,z),z]);nn.append([0,1,0]);uu.append([u,w])
for j in range(H-1):
 for i in range(W-1):
  a=j*W+i;ii.extend([(a,a+1,a+W+1),(a,a+W+1,a+W)])
assembled.append(('DeliveryLabel',(np.array(pp),np.array(nn),np.array(uu),np.array(ii))));b.write('Parcel',assembled)
