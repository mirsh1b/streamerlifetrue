"""Original Russian inventory slips. The packed carton scales differently in each size; correct the paper print in physical units."""
import math,json
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
def write_labels(out):
 for form,sx,sz,w in [('small',.97,.43,580),('desk',1.31,.45,680)]:
  angle=math.radians(-7);a=math.cos(angle);b=math.sin(angle)
  p=(sx*a,sz*b);q=(-sx*b,sz*a);norm=math.hypot(*p);long=.15*norm
  high=.088*sx*sz/norm;shear=.088*(p[0]*q[0]+p[1]*q[1])/norm
  h=round(w*high/long);skew=shear/high
  buff=round(abs(skew)*h/2)+11
  paper=(218,212,192);ink=(49,56,51);lane=(68,85,75)
  font=lambda n:ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf',n)
  im=Image.new('RGB',(w,h),paper);d=ImageDraw.Draw(im);L=buff;R=w-buff
  d.rectangle((L,9,R,35),fill=lane);d.text((L+9,11),'СТУДИЯ   /   ДОСТАВКА ОБОРУДОВАНИЯ',font=font(15),fill=(238,232,210))
  d.text((L+2,43),'КОВРИК ДЛЯ МЫШИ' if form=='small' else 'БОЛЬШОЙ КОВРИК',font=font(28),fill=ink)
  d.line((L+2,81,R-2,81),fill=lane,width=2)
  d.text((L+2,87),'34 × 27 см' if form=='small' else '110 × 46 см',font=font(21),fill=ink)
  d.text((L+168,93),'ТКАНЬ  /  НЕ СГИБАТЬ',font=font(15),fill=lane)
  d.line((R-35,h-18,R-2,h-18),fill=lane,width=2);d.line((R-2,h-18,R-2,h-34),fill=lane,width=2)
  # Cancel the perspective-free shear introduced by the real 7 degree source decal plus anisotropic carton scale.
  result=im.transform(im.size,Image.Transform.AFFINE,(1,-skew,skew*h*.5,0,1,0),Image.Resampling.BICUBIC,fillcolor=paper)
  name='parcel_'+form+'_albedo.jpg';result.save(out/name,quality=94,subsampling=0,optimize=True)
  mat=dict(baseColor=[1,1,1,1],metal=0,smooth=.19,albedo=name,normal='',mask='',twoSided=False)
  (out/('Parcel_'+form+'.stmat')).write_text(json.dumps(mat,separators=(',',':'))+'\n')
if __name__=='__main__':write_labels(Path(__file__).resolve().parents[1]/'Resources/Workstation/Mats')
