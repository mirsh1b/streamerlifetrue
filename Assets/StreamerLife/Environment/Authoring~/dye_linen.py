"""A single dye-ready carrier from the actual photographed cloth; never change opacity or UVs."""
from PIL import Image
from pathlib import Path
import numpy as np,sys
r=Path(sys.argv[1]);src=np.asarray(Image.open(r/'Linen_Color.jpg').convert('L'),dtype='float32')
med=np.median(src)
# Match 237 sRGB at median and retain real yarn contrast, with headroom, without blank white clipping.
delta=src-med;neutral=237+np.where(delta>0,15*np.tanh(delta/17),delta*.92)
Image.fromarray(np.uint8(np.rint(neutral))).convert('RGB').save(r/'LinenDye_Color.jpg',quality=98,optimize=True,subsampling=0)
