"""The real 47-part CC0 studio mic has rigid hinges. Capture joint membership in the shipped vertex order."""
import json, gzip,struct
from collections import defaultdict
import buildset as b
from author_mic_assembly import springs,steel,PAIRS,O
orig=b.segmented('microphone-set');groups=defaultdict(list)
for i in range(60,107):
 if i in (69,75):continue
 name,mi,v,*_=orig[i]
 k=0 if i in (61,62,63,64,66,68) else (1 if i<=70 else (2 if i<=75 else 3))
 groups[b.matname('microphone-set',mi)].append((k,len(v)))
groups['microphone-set_microphone_set_pop'].append((3,2*79*7*2))
for joint,geo in springs():groups[steel].append((joint,len(geo[0])))
file=gzip.decompress((b.RES/'StudioMic.stmesh').read_bytes());p=8;runs=[]
for _ in range(struct.unpack_from('<i',file,4)[0]):
 n=struct.unpack_from('<i',file,p)[0];p+=4;key=file[p:p+n].decode();p+=n;nv,ni=struct.unpack_from('<ii',file,p);p+=48+16*nv+2*ni;assert sum(n for k,n in groups[key])==nv
 for k,n in groups[key]:
  if runs and runs[-1]['joint']==k:runs[-1]['count']+=n
  else:runs.append(dict(joint=k,count=n))
assert p==len(file)
def guide(xyz,j):return {'p':xyz,'joint':j}
budget=[[.555,.966,.151],[.551,.943,.171],[.53,.843,.167],[.524,.757,.156],[.515,.745,.198],[.542,.746,.335],[.55,.717,.362],[.535,.466,.354],[.491,.303,.288]]
studio=[[.40,1.052,-.165],[.399,1.025,-.163],[.423,1.012,-.13],[.494,1.082,.04],[.527,1.152,.125],[.598,1.019,.238],[.63,.842,.318],[.64,.772,.339],[.641,.717,.367],[.59,.48,.369],[.491,.303,.288]]
# All pivots below use the original asset's local frame, before its mirrored desk layout transform.
r=dict(runs=runs,pivots=[[0,.11,-.035],[.12,.44,-.215],[.24,.375,-.515]],axis=[.8320503,0,.5547002],angles=[0,-40,12,-24],
 budgetGuide=[guide(v,j) for v,j in zip(budget,[1,1,1,2,3,4,0,0,0])],studioGuide=[guide(v,j) for v,j in zip(studio,[3,3,3,2,2,1,1,0,0,0,0])],
 budgetGuideTravel=[[-.169,.001,-.407],[-.103,0,-.415],[-.105,0,-.193]],
 budgetPath=[[.545,.101],[.442,.094],[.443,-.050],[.443,-.118],[.443,-.190],[.430,-.241],[.39,-.259],[.348,-.274],[.257,-.273],[.206,-.273]])
def v3(a):return dict(x=float(a[0]),y=float(a[1]),z=float(a[2]))
r['mountPins']=[dict(joint=joint,rail=v3(rail-O),eye=v3(eye-O))for joint,A,B,railA,railB in PAIRS for eye,rail in [(A,railA),(B,railB)]]
r['pivots']=[v3(x) for x in r['pivots']];r['axis']=v3(r['axis'])
r['budgetGuideTravel']=[v3(x) for x in r['budgetGuideTravel']];r['budgetPath']=[dict(x=x,y=z) for x,z in r['budgetPath']]
for name in ['budgetGuide','studioGuide']:
 for g in r[name]:g['p']=v3(g['p'])
(b.RES/'MicrophoneMechanism.json').write_text(json.dumps(r,separators=(',',':'))+'\n')
print('Studio rigid membership:',runs)
