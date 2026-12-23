from pathlib import Path
import numpy as np
from scipy import signal
from scipy.io import wavfile
import subprocess as sp,json,hashlib,os
P=Path(os.environ['STL_ASSET_CACHE']); OUT=Path(__file__).resolve().parents[1]/'Resources/StreamerAudio';OUT.mkdir(parents=True,exist_ok=True)
fs=24000;rg=np.random.default_rng(20261223)
def read(src):
 p=sp.run(['ffmpeg','-loglevel','error','-i',str(P/src),'-f','f32le','-ac','1','-ar',str(fs),'-'],capture_output=True,check=True)
 return np.frombuffer(p.stdout,'<f4').astype(float)
def taper(x,sec=.006):
 k=min(int(sec*fs),len(x)//2);win=np.sin(np.linspace(0,np.pi/2,k))**2;x=x.copy();x[:k]*=win;x[-k:]*=win[::-1];return x
def norm(x,peak):return x*(peak/max(.0001,np.max(np.abs(x))))
def filt(x,cut,mode='lowpass'):return signal.sosfiltfilt(signal.butter(3,cut,btype=mode,fs=fs,output='sos'),x)
def periodic_noise(sec,low,high):
 n=int(sec*fs);f=np.fft.rfftfreq(n,1/fs);spc=np.fft.rfft(rg.normal(size=n))
 spc*=1/(1+(f/high)**5)*(1-1/(1+(f/max(1,low))**5));return np.fft.irfft(spc,n)
def save(name,x,ogg=True):
 a=np.rint(np.clip(x,-.97,.97)*32767).astype('<i2')
 if ogg:
  sp.run(['ffmpeg','-hide_banner','-loglevel','error','-y','-f','s16le','-ar',str(fs),'-ac','1','-i','-','-c:a','libvorbis','-q:a','5',str(OUT/(name+'.ogg'))],input=a.tobytes(),check=True)
 else:wavfile.write(OUT/(name+'.wav'),fs,a)
def tune(seq,sec=.31,timbre=(1,.18,.04)):
 t=np.arange(int(fs*sec))/fs;x=np.zeros(len(t))
 for onset,f,amp in seq:
  u=t-onset;e=np.where(u>=0,(1-np.exp(-np.maximum(u,0)*520))*np.exp(-np.maximum(u,0)*21),0)
  x+=amp*sum(k*np.sin(2*np.pi*f*(h+1)*u)*np.exp(-np.maximum(u,0)*h*8) for h,k in enumerate(timbre))*e
 return taper(x)
# Each floor step derives from a different measured heel impact in Kenney's real source clip.
src=read('sfx-walking.ogg')
for i,pos in enumerate([.47,1.20,2.025,3.675]):
 start=int((pos-.045)*fs); x=src[start:start+int(.285*fs)]
 for hall in [False,True]:
  z=filt(x,4500 if hall else 2850);z=filt(z,68 if hall else 50,'highpass')
  if hall:
   j=np.pad(z,(0,1300));j[392:392+len(z)]+=.20*z;j[721:721+len(z)]+=.11*z;z=j
  save('step_%s_%d'%('hall' if hall else 'room',i),norm(taper(z),.36))
# Native CC0 action sounds used as transients, not ambient loops.
for family,count,key in [('pickup',2,'placement'),('install',2,'placement'),('switch',2,'toggle'),('click',3,'rotate')]:
 for i in range(count):
  fn=(key+'-'+('abc'[(i+(family=='install'))%3]) if key=='placement' else key)
  x=read('sfx-'+fn+'.ogg');rate=[.96,1.05,.90][i];x=signal.resample(x,max(1,round(len(x)/rate)))
  if family=='install':x=np.r_[x,np.zeros(int(.065*fs)),.6*x[::-1]]
  save(family+'_'+str(i),norm(taper(x,.0015),.40 if family!='click' else .34))
for i in range(2):
 t=np.arange(int(.56*fs))/fs;grain=periodic_noise(.56,110,2100); e=(np.sin(np.pi*t/.56)**2)*(.42+.35*np.sin(2*np.pi*(9+i)*t)**2)
 squeak=.17*np.sin(2*np.pi*(225*t+76*t*t)+1.4*np.sin(2*np.pi*7*t))*e; x=grain*e+squeak
 save('chair_'+str(i),norm(taper(x),.31))
for family,melody,num in [('sort',[610,820],2),('miss',[335,247],2),('answer',[690,880],2),('start',[392,494,587],1),('end',[587,494,392],1),('pulse',[540,380],3),('tag',[810,1020],2),('round-win',[494,622,740],1),('round-loss',[440,370,294],1),('upgrade',[523,659,784],1)]:
 for i in range(num):
  seq=[(n*(.038 if family=='pulse' else .078),(f*(1+.018*i)),1/(1+n*.18))for n,f in enumerate(melody)]
  save(family+'_'+str(i),norm(tune(seq,sec=(.22 if family in ('tag','pulse') else .49)),.29 if family=='pulse' else .38))
# Periodic fan blade pass and air noise with no reseeding/click at loop point.
dur=4;t=np.arange(fs*dur)/fs;air=periodic_noise(dur,35,1350); blade=(np.sin(2*np.pi*172*t)+.21*np.sin(2*np.pi*344*t))*.038; rotor=.018*np.sin(2*np.pi*43*t)
fan=(air*.24+blade+rotor)*(.94+.05*np.cos(2*np.pi*t/dur));save('fan',norm(fan,.24),False)
# Room-window sound is heavily band limited and mono before Unity's distance attenuation. Crosslap equal-power at the edge.
city=read('sfx-ambience.ogg');start=int(8.0*fs);length=fs*13;k=fs*2;city=filt(filt(city[start:start+length+k],1080),65,'highpass');u=np.linspace(0,1,k,endpoint=False);mix=city[length:length+k]*np.cos(u*np.pi*.5)+city[:k]*np.sin(u*np.pi*.5)
city=np.r_[mix,city[k:length]];save('window',norm(city,.31))
dur=1.65;t=np.arange(round(dur*fs))/fs;dry=np.zeros(len(t))
for at,length,f in [(.09,.24,175),(.43,.33,225),(.92,.48,196)]:
 u=np.clip((t-at)/length,0,1);amp=np.sin(u*np.pi)**1.85*(t>=at)*(t<at+length)
 ph=2*np.pi*(f*t+(.12/(2*np.pi*4))*np.sin(2*np.pi*4*t))
 for h in range(1,32):dry+=amp*np.sin(ph*h+.1*h)/h**.90
# Both devices hear EXACTLY the same test source; control spectral/noise differences rather than a loudness trick.
clean=filt(filt(dry,9900),55,'highpass')+.00065*rg.normal(size=len(t))
cheap=np.tanh(1.25*filt(filt(dry,3450),165,'highpass'))+.024*np.sin(2*np.pi*50*t)+.014*rg.normal(size=len(t))
for key,a in [('studio',clean),('budget',cheap)]:
 a*=.142/max(1e-8,np.sqrt(np.mean(a*a)));save('mic_'+key,taper(a,.025))
# Source provenance only for inputs actually used. Exclude unused assets.
rows=[]
for repo,sha,keys in [('Starter-Kit-FPS','185fd2326d74a5cf858cffc616f87cf9696f9cc0',['walking']),('Starter-Kit-City-Builder','4535092b740b378b700efd9df9e27a631815b84a',['placement-a','placement-b','placement-c','rotate','toggle','ambience'])]:
 for k in keys:
  rows.append(dict(author='Kenney',asset=k,license='CC0-1.0',licenseDeclaration='https://github.com/KenneyNL/'+repo+'/blob/'+sha+'/README.md#license',source='https://raw.githubusercontent.com/KenneyNL/'+repo+'/'+sha+'/sounds/'+k+'.ogg',sourceSha256=hashlib.sha256((P/('sfx-'+k+'.ogg')).read_bytes()).hexdigest()))
(OUT.parent.parent/'SOURCES.json').write_text(json.dumps(rows,indent=2)+'\n')
