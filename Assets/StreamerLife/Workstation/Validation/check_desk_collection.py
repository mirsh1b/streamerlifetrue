"""Asset-only catalog/cardboard/physical fit gate. USD/GPU output or in-game prices are not verified here."""
import json,sys
from pathlib import Path
import numpy as np
from PIL import Image
root=Path(__file__).resolve().parents[1];sys.path.insert(0,str(root/'Authoring~'))
from preview_pose import data
r=root/'Resources/Workstation';a=r/'Mats';layout={o['name']:o for o in json.loads((r/'Placement.json').read_text())['objects']}
assert 'Lamp' not in layout and not (r/'Lamp.stmesh').exists(),'cancelled prop still present'
for key,dims in [('MousePadStarter',(.265,.204)),('MousePadSmall',(.34,.27)),('MousePadDesk',(1.10,.46))]:
 v,n,t=data(r/(key+'.stmesh'));size=v.max(0)-v.min(0);assert np.allclose(size[[0,2]],dims,atol=.0002);assert .002< size[1] <.004 and len(t)>1000
for shape,dims,pos in [('small',(.34,.27),(.315,-.112)),('desk',(1.10,.46),(.008,-.005))]:
 hw,hd=np.array(dims)/2;assert max(abs(pos[0]-hw),abs(pos[0]+hw))<.7001 and max(abs(pos[1]-hd),abs(pos[1]+hd))<.3501
 signatures=set()
 for style in ('ink','wave','grid','amber'):
  key='mat_'+shape+'_'+style;mat=json.loads((a/(key+'.stmat')).read_text());assert all((a/mat[x]).is_file()for x in ('albedo','normal','mask'))
  im=np.asarray(Image.open(a/mat['albedo']).convert('RGB')).astype(float)
  signatures.add(tuple(np.mean(im,axis=(0,1)).round(1)))
  assert np.std(im.mean(2))>1.3 and abs((im.shape[1]/im.shape[0])/(dims[0]/dims[1])-1)<.022
 assert len(signatures)==4
# Compare the aspect of the printed slip to the actual packed, slanted 8x5 decal after each carton scale.
pv,_,_=data(r/'Parcel.stmesh');decal=pv[-40:].reshape(5,8,3)
for shape,scale in [('small',(.97,.38,.43)),('desk',(1.31,.44,.45))]:
 material=json.loads((a/('Parcel_'+shape+'.stmat')).read_text());img=Image.open(a/material['albedo'])
 u=((decal[2,-1]-decal[2,0])*scale)[[0,2]];v=((decal[-1,4]-decal[0,4])*scale)[[0,2]]
 aspect=(u@u)/abs(u[0]*v[1]-u[1]*v[0]);assert abs((img.width/img.height)/aspect-1)<.012,'print would squash Russian lettering on '+shape

colors=[json.loads((root/'Surfaces'/(k+'.stmat')).read_text())['baseColor'] for k in ('CaseSteel','CaseABS','CaseRubber','CaseIndicator')]
assert len(set(tuple(x)for x in colors))==4 and max(colors[0][:3])<.05 and colors[-1][2]>.9
print('Starter + 8 real SKU faces; 3 physical sizes; 2 packaging labels; 4 restored PC source colors; lamp absent.')
