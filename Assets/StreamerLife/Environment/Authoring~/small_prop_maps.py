import os
from pathlib import Path
from PIL import Image,ImageOps,ImageDraw,ImageFont
import sys
cache=Path(sys.argv[1]);out=Path(sys.argv[2])
for key,k in [('wooden_bowl_01','Bowl'),('food_apple_01','Apple'),('wicker_basket_02','Basket')]:
 images=cache/key/'textures'
 def find(t):return next(images.glob('*'+t+'*'))
 def im(t,mode):
  i=Image.open(find(t)).convert(mode);i.thumbnail((512,512),Image.Resampling.LANCZOS);return i
 im('_diff','RGB').save(out/(k+'_Color.jpg'),quality=92,optimize=True)
 im('_nor_gl','RGB').save(out/(k+'_Normal.jpg'),quality=92,optimize=True,subsampling=0)
 if list(images.glob('*_arm*')):ao,r,m=im('_arm','RGB').split()
 else:r=im('_rough','L');ao=Image.new('L',r.size,255);m=Image.new('L',r.size,0)
 Image.merge('RGBA',(m,ao,Image.new('L',r.size,255),ImageOps.invert(r))).save(out/(k+'_Mask.png'),optimize=True)
sn=Image.new('RGB',(320,390),(217,212,182));d=ImageDraw.Draw(sn)
f=lambda n,b=False:ImageFont.truetype(str(Path(os.environ.get('DEJAVU_FONT_DIR','/usr/share/fonts/truetype/dejavu'))/('DejaVuSans'+('-Bold' if b else '')+'.ttf')),n)
d.text((24,35),'ПЛАН ЭФИРА',font=f(27,True),fill=(59,72,65));d.line((24,85,294,85),fill=(116,120,100),width=2)
for i,t in enumerate(['Проверить звук','Налить воды','Начать вовремя']):
 y=122+i*55;d.rectangle((26,y+7,39,y+20),outline=(93,101,87),width=2);d.text((53,y),t,font=f(19),fill=(68,81,75))
d.text((25,307),'18:20',font=f(36,True),fill=(136,79,56));sn.save(out/'Note_Color.jpg',quality=92,optimize=True)
