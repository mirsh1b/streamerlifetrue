"""Combine six geometry/lighting-identical native renders; no retouch, color grading or compositing into the pictures."""
from pathlib import Path
import numpy as np,json,sys,os
from PIL import Image,ImageDraw,ImageFont
src,out,palette=map(Path,sys.argv[1:4]);cfg=json.loads(palette.read_text())
rows=[(cfg['floor'][i],cfg['ceiling'][i],Image.open(src/f"{i}-{cfg['floor'][i]['id']}-{cfg['ceiling'][i]['id']}.png").convert('RGB')) for i in range(6)]
w,h=rows[0][-1].size
assert all(im.size==(w,h) for _,_,im in rows)
def rgb(im,uv):
 x1,y1,x2,y2=uv;a=np.asarray(im)[int(y1*h):int(y2*h),int(x1*w):int(x2*w)]
 return np.median(a.reshape(-1,3),axis=0)
# Unoccluded material patches on the packed room floor and ceiling, using the finishes camera.
floor=[rgb(im,(.63,.90,.70,.97)) for _,_,im in rows];ceil=[rgb(im,(.47,.035,.56,.11)) for _,_,im in rows]
assert floor[1].mean()>floor[5].mean()+22 and floor[0].mean()>floor[5].mean()+13,floor
assert ceil[1].mean()>ceil[5].mean()+22,ceil
pad=12;labelh=38;head=64
sheet=Image.new('RGB',(2*w+3*pad,head+3*(h+labelh+pad)+pad),(28,31,34))
d=ImageDraw.Draw(sheet);fonts=Path(os.environ.get('DEJAVU_FONT_DIR','/usr/share/fonts/truetype/dejavu'))
font=lambda n,b=False:ImageFont.truetype(str(fonts/('DejaVuSans'+('-Bold' if b else '')+'.ttf')),n)
d.text((pad,7),'Квартира • отделка пола и потолка',font=font(23,True),fill=(240,239,231))
d.text((pad,39),'Пол и потолок выбираются отдельно. Здесь 6 из 36 сочетаний. Blender Cycles, не кадры Unity.',font=font(15),fill=(192,197,194))
for i,(fl,ce,im) in enumerate(rows):
 x=pad+(i%2)*(w+pad);y=head+(i//2)*(h+labelh+pad)
 sheet.paste(im,(x,y));d.text((x+1,y+h+5),fl['label']+'   /   '+ce['label'],font=font(17,True),fill=(231,232,224))
sheet.save(out);print('Compared six physically rendered floor/ceiling pairs, true crop medians:',floor,ceil)
