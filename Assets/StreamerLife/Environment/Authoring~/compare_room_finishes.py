"""Arrange real native-resolution room stills without retouching pixel content. Accepts wall, curtain or surfaces."""
from pathlib import Path
import numpy as np,json,sys,os
from PIL import Image,ImageDraw,ImageFont
def compare(mode,src,out,palette):
 src,out,palette=map(Path,(src,out,palette));cfg=json.loads(palette.read_text())
 if mode=='surfaces':
  entries=[(f"{i}-{cfg['floor'][i]['id']}-{cfg['ceiling'][i]['id']}.png",cfg['floor'][i]['label']+'   /   '+cfg['ceiling'][i]['label']) for i in range(6)]
  title='Квартира • отделка пола и потолка'
  caption='Пол и потолок выбираются отдельно. Здесь 6 из 36 сочетаний. Blender Cycles, не кадры Unity.'
 else:
  entries=[(str(i)+'-'+c['id']+'.png',f"{i+1:02d}   {c['label']}") for i,c in enumerate(cfg['choices'])]
  title='Квартира • '+('шесть вариантов стен' if mode=='wall' else 'шесть цветов закрытых штор')
  caption='Один ракурс и дневной свет. Blender Cycles по игровым мешам, не захват Unity.'
 rows=[(Image.open(src/f).convert('RGB'),name) for f,name in entries];w,h=rows[0][0].size
 assert len(rows)==6 and all(im.size==(w,h) for im,_ in rows)
 def samples(uv):
  x1,y1,x2,y2=uv
  return [np.median(np.asarray(im)[int(y1*h):int(y2*h),int(x1*w):int(x2*w)].reshape(-1,3),axis=0) for im,_ in rows]
 if mode=='surfaces':
  a=samples((.63,.90,.70,.97));b=samples((.47,.035,.56,.11));assert a[1].mean()>a[5].mean()+22 and a[0].mean()>a[5].mean()+13 and b[1].mean()>b[5].mean()+22,(a,b)
 elif mode=='wall':
  a=samples((.305,.212,.38,.28));b=samples((.022,.23,.047,.31))
  assert a[1].mean()>a[4].mean()+10 and a[4].mean()>a[5].mean()+8 and max(abs(a[1]-a[2]))>=5 and max(abs(a[2]-a[3]))>=4 and b[1].mean()>b[5].mean()+15,(a,b)
 elif mode=='curtain':
  a=samples((.525,.265,.655,.46));b=samples((.84,.17,.93,.34))
  assert a[1].mean()>a[5].mean()+40 and a[0].mean()>a[5].mean()+20 and max(abs(a[4]-a[5]))>6,(a,b)
  assert max(np.linalg.norm(v-b[0]) for v in b[1:])<35,('unexpected adjacent wall change',b)
 else:raise ValueError('Unknown comparison mode')
 pad=12;labelh=38;head=64
 sheet=Image.new('RGB',(2*w+3*pad,head+3*(h+labelh+pad)+pad),(28,31,34))
 d=ImageDraw.Draw(sheet);fonts=Path(os.environ.get('DEJAVU_FONT_DIR','/usr/share/fonts/truetype/dejavu'))
 font=lambda n,b=False:ImageFont.truetype(str(fonts/('DejaVuSans'+('-Bold' if b else '')+'.ttf')),n)
 d.text((pad,7),title,font=font(23,True),fill=(240,239,231));d.text((pad,39),caption,font=font(15),fill=(192,197,194))
 for i,(im,label) in enumerate(rows):
  x=pad+(i%2)*(w+pad);y=head+(i//2)*(h+labelh+pad)
  sheet.paste(im,(x,y));d.text((x+1,y+h+5),label,font=font(17,True),fill=(231,232,224))
 sheet.save(out);print('Compared six full native-image rectangles. Measured sRGB patches:',a,b)
if __name__=='__main__':compare(*sys.argv[1:5])
