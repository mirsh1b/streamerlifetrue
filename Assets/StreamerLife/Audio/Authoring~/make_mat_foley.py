"""Printed cloth on wood: original rubber/cloth motion with filtered, CC0 Kenney recorded contact transients."""
from pathlib import Path
import numpy as np,subprocess as sp,os
from scipy import signal
here=Path(__file__).resolve().parents[1];out=here/'Resources/StreamerAudio';cache=Path(os.environ['STL_ASSET_CACHE']);fs=24000
def band(a,lo,hi):return signal.sosfilt(signal.butter(2,[lo,hi],fs=fs,btype='bandpass',output='sos'),a)
def one(a):return a/max(.00001,np.max(np.abs(a)))
def strike(a,clip,at,g):
 i=round(at*fs);n=min(len(a)-i,len(clip)); a[i:i+n]+=clip[:n]*g
for idx,which in enumerate(['placement-a','placement-b']):
 x=sp.run(['ffmpeg','-loglevel','error','-i',str(cache/('sfx-'+which+'.ogg')),'-f','f32le','-ac','1','-ar',str(fs),'-'],capture_output=True,check=True)
 impact=np.frombuffer(x.stdout,'<f4').astype(float);i=np.flatnonzero(abs(impact)>.015)[0];impact=impact[max(0,i-24):][:int(.09*fs)];ti=np.arange(len(impact))/fs
 impact=one(band(impact,58,635)*np.exp(-ti*28))
 for large in [False,True]:
  rng=np.random.default_rng(10855+idx+9*large);duration=(.824 if large else .326)+.022*idx;t=np.arange(round(duration*fs))/fs;u=t/duration
  # The roll has two air folds, then a soft contact. Small pads land once and taper quickly.
  pulses=[(.13,.057,.52),(.41,.084,.88),(.72,.058,.35)] if large else [(.16,.049,.65),(.49,.062,.36)]
  envelope=sum(g*np.exp(-.5*((u-a)/w)**2)for a,w,g in pulses)
  cloth=one(band(rng.normal(size=len(t)),245,1960 if large else 1320))
  fine=one(band(rng.normal(size=len(t)),900,2900)); irregular=1+.17*one(band(rng.normal(size=len(t)),8,25))
  a=(.135*cloth*irregular+.034*fine)*envelope
  strike(a,impact,duration*(.77 if large else .24),.135 if large else .11)
  if large:strike(a,impact,duration*.41,.036)
  fin=int(.008*fs);r=np.sin(np.linspace(0,np.pi/2,fin))**2;a[:fin]*=r;a[-fin:]*=r[::-1]
  path=out/(('mat_unroll_' if large else 'mat_place_')+str(idx)+'.ogg')
  sp.run(['ffmpeg','-loglevel','error','-y','-threads','1','-f','s16le','-ac','1','-ar',str(fs),'-i','-','-c:a','libvorbis','-q:a','5',str(path)],input=np.int16(np.rint(a*32767)).tobytes(),check=True)
