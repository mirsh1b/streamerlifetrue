"""Quiet felt-on-wood and spring-arm motion. Real CC0 contact transients plus independently shaped friction."""
import json,os,subprocess as sp
from pathlib import Path
import numpy as np
from scipy import signal
here=Path(__file__).resolve().parents[1];cache=Path(os.environ['STL_ASSET_CACHE']);dst=here/'Resources/StreamerAudio';fs=24000
def captured(name):
 data=sp.run(['ffmpeg','-loglevel','error','-i',str(cache/('sfx-'+name+'.ogg')),'-f','f32le','-ac','1','-ar',str(fs),'-'],capture_output=True,check=True)
 a=np.frombuffer(data.stdout,'<f4').astype(float);i=np.flatnonzero(np.abs(a)>.015)[0];return a[max(0,i-24):]
def band(x,low,high):return signal.sosfilt(signal.butter(2,[low,high],btype='bandpass',fs=fs,output='sos'),x)
def add(a,v,when,level):
 i=round(when*fs);n=min(len(a)-i,len(v));a[i:i+n]+=v[:n]*(level/max(.001,np.max(np.abs(v))))
def norm(x):return x/max(1e-8,np.sqrt(np.mean(x*x)))
for upgraded in [False,True]:
 for index in range(2):
  rg=np.random.default_rng(20261230+index+2*upgraded)
  length=(.68 if upgraded else .61)+.037*index;t=np.arange(round(length*fs))/fs;f=t/length
  env=np.sin(np.pi*f)**1.35;grain=band(rg.normal(size=len(t)),140 if upgraded else 90,2050 if upgraded else 1120)
  rough=norm(band(rg.normal(size=len(t)),5,24));a=(.047 if upgraded else .083)*norm(grain)*env*(.8+.15*np.tanh(rough))
  if upgraded:
   # Very light spring bending and two real, damped mechanical joint contacts, not a notification.
   p=2*np.pi*(t*(245+9*index)+27*t*t+1.6*t*t*t);a+=.037*env*np.sin(p)*np.sin(.5*np.pi*f)**.8
   transient=band(captured('rotate'),200,2500);add(a,transient[:int(.055*fs)],.07,.062);add(a,band(captured('toggle'),100,1700)[:int(.06*fs)],length-.085,.073)
  else:
   add(a,band(captured('placement-b' if index else 'placement-a'),70,1200)[:int(.055*fs)],length-.10,.095)
  edge=int(.012*fs);w=np.sin(np.linspace(0,np.pi/2,edge))**2;a[:edge]*=w;a[-edge:]*=w[::-1]
  a*=.24/max(1e-8,np.max(np.abs(a)));name=('mic_arm_' if upgraded else 'mic_slide_')+str(index)+'.ogg'
  sp.run(['ffmpeg','-loglevel','error','-y','-threads','1','-f','s16le','-ac','1','-ar',str(fs),'-i','-','-c:a','libvorbis','-q:a','5',str(dst/name)],input=np.int16(np.rint(a*32767)).tobytes(),check=True)
