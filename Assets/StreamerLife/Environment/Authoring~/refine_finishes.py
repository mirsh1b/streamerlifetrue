"""Art-directed finish variants from licensed photographed surfaces, not synthetic textures."""
from PIL import Image,ImageOps
from pathlib import Path
import numpy as np,sys
cache=Path(sys.argv[1]);out=Path(sys.argv[2])
def neutral(input_file,rgb,variation):
 im=Image.open(input_file).convert('L');im.thumbnail((512,512),Image.Resampling.LANCZOS)
 v=np.asarray(im,dtype='float32');med=np.percentile(v,50);v=np.clip((v-med)*variation,-38,30)
 return Image.fromarray(np.uint8(np.clip(v[:,:,None]+np.array(rgb,dtype='float32'),0,255)))
def transferred(deck,game,rgb,amp):
 base=cache/deck
 im=neutral(base/'Diffuse.jpg',rgb,amp) if rgb else Image.open(base/'Diffuse.jpg').convert('RGB');im.thumbnail((512,512),Image.Resampling.LANCZOS);im.save(out/(game+'_Color.jpg'),quality=92,optimize=True)
 normal=Image.open(base/'nor_gl.jpg').convert('RGB');normal.thumbnail((512,512),Image.Resampling.LANCZOS);normal.save(out/(game+'_Normal.jpg'),quality=91,subsampling=0,optimize=True)
 arm=Image.open(base/'arm.jpg').convert('RGB');arm.thumbnail((512,512),Image.Resampling.LANCZOS);ao,rough,metal=arm.split()
 Image.merge('RGBA',(metal,ao,Image.new('L',ao.size,255),ImageOps.invert(rough))).save(out/(game+'_Mask.png'),optimize=True)
neutral(cache/'wall/Diffuse.jpg',(217,212,201),1.08).save(out/'Plaster_Color.jpg',quality=93,optimize=True)
transferred('cloth','Linen',(178,180,167),1.65)
transferred('rug','Rug',(151,143,128),1.05)
transferred('veneer','Wood',None,0)
