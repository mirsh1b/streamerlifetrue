"""Decode shipped audio, not the synthesis buffers. Requires ffmpeg and NumPy."""
from pathlib import Path
import numpy as np,subprocess,re,hashlib
P=Path(__file__).resolve().parents[1]/'Resources/StreamerAudio'
F=24000
def read(p):
 d=subprocess.run(['ffmpeg','-threads','1','-v','error','-i',str(p),'-f','f32le','-ac','1','-ar',str(F),'-'],capture_output=True,check=True)
 return np.frombuffer(d.stdout,'<f4').astype(float)
def rms(x):return np.sqrt(np.mean(x*x))
def run():
 cues={p.stem:read(p) for p in P.iterdir() if p.suffix in ('.wav','.ogg')}
 assert len(cues)==47
 for family,count in {'mat_place':2,'mat_unroll':2,'mic_arm':2,'mic_slide':2,'step_room':4,'step_hall':4,'click':3,'chair':2,'switch':2,'pickup':2,'install':2,'sort':2,'miss':2,'answer':2,'pulse':3,'tag':2,'round-win':1,'round-loss':1,'upgrade':1,'start':1,'end':1}.items():
  selected=[cues[f'{family}_{i}']for i in range(count)];assert len({hashlib.sha256(a.tobytes()).digest()for a in selected})==count,family
 for k,a in cues.items():
  assert len(a)>40 and np.isfinite(a).all() and rms(a)>.0005 and np.abs(a).max()<.96,(k,len(a),rms(a))
 for i in range(2):
  small,big=(cues[k+'_'+str(i)]for k in ('mat_place','mat_unroll'))
  assert .30<len(small)/F<.37 and .80<len(big)/F<.87 and max(abs(big))<.32 and max(abs(small))<.32
 good,bad=cues['mic_studio'],cues['mic_budget']
 assert len(good)==len(bad) and abs(len(good)/F-1.65)<.025
 level_ratio=20*np.log10(rms(good)/rms(bad));assert abs(level_ratio)<1
 # same timing at two devices without access to a real recording device
 noisefloor=20*np.log10(rms(bad[900:1900])/rms(good[900:1900]));assert noisefloor>12
 for name in ('fan','window'):
  a=cues[name];jump=abs(a[-1]-a[0]);threshold=max(.003,4*rms(np.diff(np.r_[a[:350],a[-350:]])))
  assert jump<threshold,(name,jump,threshold)
 mix=(P/'ApartmentMix.mixer').read_text();assert all('name: '+k in mix for k in ('MasterDb','RoomDb','UiDb'))
 obj=set(re.findall(r'^--- !u!\d+ &(\d+)',mix,re.M));refs=set(re.findall(r'fileID: (\d+)',mix))-{'0'}
 assert refs==obj and len(obj)==8,(refs,obj)
 print(f'{len(cues)} clips decoded; peak {max(np.abs(a).max()for a in cues.values()):.3f}, mic RMS delta {level_ratio:.2f} dB, noise-floor difference {noisefloor:.1f} dB. All 8 mixer objects reachable.')
if __name__=='__main__':run()
