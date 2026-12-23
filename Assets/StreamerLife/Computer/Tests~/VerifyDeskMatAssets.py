"""Offline data check, no Unity Editor required. Uses Pillow. Never loads or changes a player save."""
from pathlib import Path
import hashlib, re
from PIL import Image, ImageStat

game=Path(__file__).resolve().parents[2]
catalog=(game/'Persistence'/'DeskMatCatalog.cs').read_text(encoding='utf-8')
fabrics=game/'Workstation'/'Resources'/'Workstation'/'Mats'
rows=re.findall(r'new DeskMatProduct\("(mat_[^"]+)", "[^"]+", "([^"]+)", DeskMatSize\.(\w+), (\d+), (\d+), (\d+)\)',catalog)
assert len(rows)==8,'There must be exactly eight distinct purchasable fabrics.'
names=set(); prices={}; blobs=set()
for sku,style,kind,amount,width,depth in rows:
    path=fabrics/(sku[4:]+'_albedo.jpg')
    with Image.open(path) as image:
        image.load()
        assert min(image.size)>=400 and min(ImageStat.Stat(image.convert('RGB')).var)>.15,sku+' missing usable visible fabric'
        assert abs(image.width/image.height-int(width)/int(depth))<.08,sku+' image stretch would distort product'
    material=(fabrics/(sku+'.stmat')).read_text(encoding='utf-8')
    assert sku[4:]+'_albedo' in material,sku+' is not the material used by the physical object'
    assert path.with_name(path.name+'.meta').is_file(),sku+' import metadata missing'
    assert sku not in names and int(amount)>0
    names.add(sku);blobs.add(hashlib.sha256(path.read_bytes()).digest());prices.setdefault(kind,[]).append(int(amount))
assert len(blobs)==8 and len(prices['Small'])==len(prices['Large'])==4
print('PASS: eight priced designs, unique real textured images, complete import data, physical materials and scale.')
