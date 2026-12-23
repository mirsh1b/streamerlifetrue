"""Offline look-dev of the same serialized hinge/guide and color specification, not a Unity Game View capture."""
import numpy as np,math,json,gzip,struct
from pathlib import Path
unit=np.eye(4)
def v3(a):return np.array([a['x'],a['y'],a['z']])
def translate(v):
 m=unit.copy();m[:3,3]=v;return m
def rotate(axis,degrees):
 x,y,z=axis/np.linalg.norm(axis);s=math.sin(math.radians(degrees));c=math.cos(math.radians(degrees));k=1-c
 m=unit.copy();m[:3,:3]=[[c+x*x*k,x*y*k-z*s,x*z*k+y*s],[y*x*k+z*s,c+y*y*k,y*z*k-x*s],[z*x*k-y*s,z*y*k+x*s,c+z*z*k]];return m
def apply(m,p):return p@ m[:3,:3].T+m[:3,3]
def vec(m,p):return p@np.linalg.inv(m[:3,:3])
def data(path):
 raw=gzip.decompress(path.read_bytes());off=8;V=[];N=[];tris=[];base=0
 for _ in range(struct.unpack_from('<i',raw,4)[0]):
  l=struct.unpack_from('<i',raw,off)[0];off+=4+l;nv,ni,*bb=struct.unpack_from('<ii10f',raw,off);off+=48
  v=np.frombuffer(raw,'<u2',3*nv,off).reshape(-1,3)/65535*np.array(bb[3:6])+bb[:3];off+=6*nv
  n=np.frombuffer(raw,'<i2',3*nv,off).reshape(-1,3)/32767;off+=10*nv
  t=np.frombuffer(raw,'<u2',ni,off).astype(int).reshape(-1,3)+base;off+=ni*2
  V.append(v);N.append(n);tris.append(t);base+=nv
 assert off==len(raw);return np.vstack(V),np.vstack(N),np.vstack(tris)
class Registration:
 def __init__(self,src,mousepad='mat_starter'):
  self.mousepad=mousepad;self.src=src;self.plan=json.loads((src/'MicrophoneMechanism.json').read_text());self.layout={s['name']:s for s in json.loads((src/'Placement.json').read_text())['objects']};self.rigs={};self.guide={}
 def rest(self,key):
  s=self.layout[key];return translate(s['p'])@rotate(np.array([0,1,0]),s['r'][1])@np.diag(s['s']+[1])
 def support_height(self,xz):
  wide=self.mousepad.startswith('mat_desk_');small=self.mousepad.startswith('mat_small_')
  center=np.array([-.097,.028])if wide else np.array([.315,-.112])
  half=np.array([.550,.230])if wide else (np.array([.170,.135]) if small else np.array([.1325,.102]))
  edge=(half-np.abs(xz-center)).min();f=np.clip((edge+.045)/.062,0.,1.);return .00305*f*f*(3-2*f)
 def matrices(self,t):
  a=self.plan['angles'];p0,p1,p2=(v3(x) for x in self.plan['pivots']);axis=v3(self.plan['axis']);up=np.array([0,1,0]);high=self.rest('StudioMic');old=self.rest('OldMic')
  swivel=rotate(up,a[0]*t);lift=rotate(axis,a[1]*t);reach=rotate(axis,(a[2]-a[1])*t)
  B=high@translate(p0)@swivel@lift
  C=B@translate(p1-p0)@reach
  D=C@translate(p2-p1)@np.linalg.inv(lift@reach)@rotate(up,a[3]*t)
  sk=[unit,B@np.linalg.inv(high@translate(p0)),C@np.linalg.inv(high@translate(p1)),D@np.linalg.inv(high@translate(p2))]
  bez=np.asarray([(p['x'],p['y']) for p in self.plan['budgetPath']]);f=max(0,min(1,t))*3;k=min(2,int(f));f-=k;h=1-f;j=3*k
  xz=h**3*bez[j]+3*h*h*f*bez[j+1]+3*h*f*f*bez[j+2]+f**3*bez[j+3]
  current=translate([xz[0],old[1,3]+self.support_height(xz)+.009*math.sin(math.pi*t),xz[1]])@rotate(up,self.layout['OldMic']['r'][1]+20*t)
  low=[unit,current@np.linalg.inv(old)]+[translate(v3(a)*t)for a in self.plan['budgetGuideTravel']]
  return sk,low
 def weights(self,key,V):
  if key=='StudioMic':return np.eye(4)[np.repeat([r['joint']for r in self.plan['runs']],[r['count']for r in self.plan['runs']])]
  guide=self.plan['budgetGuide' if key=='BudgetLead' else 'studioGuide'];joints=np.array([r['joint']for r in guide]);r=np.array([v3(x['p'])for x in guide]);ab=np.diff(r,axis=0);u=np.clip(np.sum((V[:,None,:]-r[None,:-1,:])*ab[None,:,:],axis=2)/np.sum(ab*ab,axis=1),0,1);d=np.sum((V[:,None,:]-r[None,:-1,:]-u[:,:,None]*ab)**2,axis=2);k=d.argmin(axis=1);f=u[np.arange(len(V)),k];f=f*f*(3-2*f);W=np.zeros((len(V),joints.max()+1));i=np.arange(len(V));W[i,joints[k]]+=1-f;W[i,joints[k+1]]+=f;return W
 def world(self,key,t,source=None):
  if key not in self.rigs:
   v,n,tri=source if source is not None else data(self.src/(key+'.stmesh'));r=self.rest(key);self.rigs[key]=(apply(r,v),vec(r,n),tri)
  v,n,tri=self.rigs[key]
  if key not in ('StudioMic','StudioLead','OldMic','BudgetLead') or (not t and key in ('StudioMic','StudioLead')):return v,n,tri
  sk,low=self.matrices(t);bones=sk if key in ('StudioMic','StudioLead') else low
  if key=='OldMic':return apply(low[1],v),vec(low[1],n),tri
  if key not in self.guide:self.guide[key]=self.weights(key,v)
  weights=self.guide[key];P=np.zeros_like(v);N=np.zeros_like(n)
  for b,m in enumerate(bones):
   w=weights[:,b,None];P+=w*apply(m,v);N+=w*vec(m,n)
  return P,N/np.maximum(np.linalg.norm(N,axis=1,keepdims=True),1e-8),tri
def preview_finish(mat,styles,index):
 import bpy
 if index==0:return mat
 word=styles[index];m=mat.copy();m.name=mat.name+'/'+str(index);nt=m.node_tree;bs=nt.nodes.get('Principled BSDF');base=bs.inputs['Base Color'];color=base.links[0].from_socket
 mul=nt.nodes.new('ShaderNodeMixRGB');mul.blend_type='MULTIPLY';mul.inputs[0].default_value=1;mul.inputs[2].default_value=tuple(word['linearMultiplier'])+(1,);nt.links.new(color,mul.inputs[1]);nt.links.new(mul.outputs[0],base)
 rough=bs.inputs['Roughness'];origr=rough.links[0].from_socket;remap=nt.nodes.new('ShaderNodeMapRange');nt.links.new(origr,remap.inputs['Value'])
 remap.inputs['To Min'].default_value=1-word['smoothMax'];remap.inputs['To Max'].default_value=1-word['smoothMin'];nt.links.new(remap.outputs['Result'],rough);return m
