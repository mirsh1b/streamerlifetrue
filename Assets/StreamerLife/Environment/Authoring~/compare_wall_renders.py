"""Arrange actual matched-frame CPU stills without altering the underlying rendered pixels."""
from pathlib import Path
import sys,json,os
import numpy as np
from PIL import Image,ImageDraw,ImageFont
src,out,palette=map(Path,sys.argv[1:4]);choices=json.loads(palette.read_text())['choices']
images=[Image.open(src/(str(i)+'-'+c['id']+'.png')).convert('RGB') for i,c in enumerate(choices)]
w,h=images[0].size
assert all(im.size==(w,h) for im in images)
def patch(im,u1,v1,u2,v2):
 data=np.asarray(im)[int(h*v1):int(h*v2),int(w*u1):int(w*u2),:3]
 return np.median(data.reshape(-1,3),axis=0)
# Unoccluded patch of the wall above the sofa shelf in the architectural entry view.
stops=[patch(im,.305,.212,.38,.28) for im in images]
assert np.mean(stops[1])>np.mean(stops[4])+10 and np.mean(stops[4])>np.mean(stops[5])+8,stops
assert max(np.abs(stops[1]-stops[2]))>=5 and max(np.abs(stops[2]-stops[3]))>=4,stops
# Second patch on west side: it is naturally warm in default, distinct from the original accent and notably darker with actual charcoal.
sides=[patch(im,.022,.23,.047,.31) for im in images]
assert np.mean(sides[1])>np.mean(sides[5])+15,sides
pad=12;labelh=36;head=64
sheet=Image.new('RGB',(2*w+3*pad,head+3*(h+labelh+pad)+pad),(28,31,34))
d=ImageDraw.Draw(sheet);fonts=Path(os.environ.get('DEJAVU_FONT_DIR','/usr/share/fonts/truetype/dejavu'))
def font(n,b=False):return ImageFont.truetype(str(fonts/('DejaVuSans'+('-Bold' if b else '')+'.ttf')),n)
d.text((pad,7),'Квартира • шесть вариантов стен',font=font(23,True),fill=(240,239,231))
d.text((pad,39),'Один ракурс и дневной свет. Blender Cycles по игровым мешам, не захват Unity.',font=font(15),fill=(192,197,194))
for i,(c,im) in enumerate(zip(choices,images)):
 x=pad+(i%2)*(w+pad);y=head+(i//2)*(h+labelh+pad)
 sheet.paste(im,(x,y));d.text((x+1,y+h+5),f"{i+1:02d}   {c['label']}",font=font(18,True),fill=(231,232,224))
sheet.save(out);print('Compared six full native-image rectangles; recorded back/sides median sRGB:',stops,sides)
