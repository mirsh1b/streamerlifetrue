"""Original fictional screen-print for a rented studio; no copied brand or UI."""
import os
from pathlib import Path
import math,sys,random
from PIL import Image,ImageFont,ImageDraw
s=2;w,h=512*s,740*s;im=Image.new('RGB',(w,h),(222,215,191));d=ImageDraw.Draw(im)
def f(sz,b=False):return ImageFont.truetype(str(Path(os.environ.get('DEJAVU_FONT_DIR','/usr/share/fonts/truetype/dejavu'))/('DejaVuSans'+('-Bold' if b else '')+'.ttf')),sz*s)
def text(x,y,t,z,col,b=False):d.text((x*s,y*s),t,font=f(z,b),fill=col,stroke_width=0)
ink=(40,66,65);red=(158,71,55);spar=(198,177,142)
text(37,34,'ПОСЛЕ',47,ink,True);text(36,86,'ШЕСТИ',47,ink,True)
text(337,48,'СТУДИЯ',15,ink);text(337,73,'№ 06',23,red,True)
d.line((38*s,162*s,473*s,162*s),fill=ink,width=2*s)
# Hand-authored overlapping pulse loops in a 3 ink screenprint vocabulary.
for j in range(49):
 pts=[]
 for i in range(250):
  x=40+i*431/249;t=(i/249)*2*math.pi
  y=220+j*5.7+(26+22*math.sin(j*.052))*math.sin(t*1.35+j*.055)+15*math.cos(2*t-.2+j*.065)
  pts.append((int(x*s),int(y*s)))
 d.line(pts,fill=red if j in range(8,29) else ink,width=3*s)
d.line((38*s,591*s,473*s,591*s),fill=ink,width=2*s)
text(38,615,'ДОМАШНИЙ ЭФИР',22,ink,True);text(39,655,'СИГНАЛ   /   СЕРИЯ 01',14,ink)
text(367,619,'18:00',27,red,True)
random.seed(206);px=im.load()
for _ in range(35001):
 x=random.randrange(w);y=random.randrange(h);v=random.choice([-5,-3,3,7]);px[x,y]=tuple(max(0,min(255,c+v)) for c in px[x,y])
im.resize((512,740),Image.Resampling.LANCZOS).save(Path(sys.argv[1])/'Poster_Color.jpg',quality=92,optimize=True)
