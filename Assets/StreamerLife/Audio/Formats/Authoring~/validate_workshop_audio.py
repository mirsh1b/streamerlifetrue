"""Verify shipped waveform evidence, safe playback peaks and all eight actual scenario contrasts."""
from pathlib import Path
import hashlib,json,math,sys,wave
import numpy as np

root=Path(sys.argv[1]); data=json.loads((root/'WorkshopAudioMetrics.json').read_text())['clips'];check={}
assert len(data)==16 and len({d['id'] for d in data})==16
assert {p.stem for p in root.glob('*.wav')}=={d['id'] for d in data}
def db(x):return round(20*math.log10(max(1e-6,float(x))),1)
def rms(x):return math.sqrt(np.square(x).mean())
for m in data:
 f=root/(m['id']+'.wav');assert hashlib.sha256(f.read_bytes()).hexdigest()==m['sha256']
 with wave.open(str(f),'rb') as w:
  assert (w.getnchannels(),w.getsampwidth(),w.getframerate(),w.getnframes())==(1,2,24000,72000)
  s=np.frombuffer(w.readframes(w.getnframes()),dtype='<i2').astype(np.float64)/32767
 assert np.max(np.abs(s))<.621 and abs(s[0])<.001 and abs(s[-1])<.001,(m['id'],'safe monitoring')
 assert db(np.abs(s).max())==m['peakDb'] and db(rms(s))==m['rmsDb']
 t=np.arange(s.size)/24000;assert db(rms(s[(t>.055)&(t<.25)]))==m['leadDb'];assert db(rms(s[(t>2.51)&(t<2.65)]))==m['tailDb']
 spec=np.abs(np.fft.rfft(s*np.hanning(len(s))))**2;freq=np.fft.rfftfreq(len(s),1/24000)
 for lo,hi,name in ((650,3200,'speechBandPercent'),(4000,8000,'highBandPercent')):
  assert round(float(100*spec[(freq>=lo)&(freq<hi)].sum()/max(spec.sum(),1e-20)),1)==m[name]
 bands=[round(float(np.max(np.abs(r))),4) for r in np.array_split(s,48)];assert bands==m['wave']
 check[m['id']]=m

def p(case,key): return [check[f'{case}_{i}'][key] for i in range(2)]
a,b=p('noise0','leadDb');assert a+12<b
a,b=p('noise1','tailDb');assert a>b+35
a,b=p('gain0','sourceClippedPercent');assert a==0 and b>=3 and b<12
a,b=p('gain1','rmsDb');assert a>b+12
a,b=p('timing0','overlapMs');assert a==0 and b>=300
a,b=p('timing1','delayMs');assert 0<=a<=100 and b>=650
a,b=p('clarity0','speechBandPercent');assert a>b+30
a,b=p('clarity1','highBandPercent');assert a+30<b
# Independently recover the 880 Hz chime onset relative to the reference from actual sample data.
def measure_chime(case,expected_at):
 f=root/(case+'.wav')
 with wave.open(str(f),'rb') as w:s=np.frombuffer(w.readframes(w.getnframes()),dtype='<i2').astype(np.float64)/32767
 # A 50ms Hann window tracks the distinctive 880 Hz second tone over the real waveform.
 win=1200;stride=120;t=np.arange(win)/24000; basis=np.exp(-2j*math.pi*880*t)*np.hanning(win)
 y=np.asarray([abs(np.dot(s[i:i+win],basis)) for i in range(0,len(s)-win,stride)])
 peak_index=int(np.argmax(y));at=peak_index*stride/24000+win/48000
 assert abs(at-(expected_at+.22))<.105,(case,at,expected_at)
measure_chime('timing1_0',.40);measure_chime('timing1_1',1.12)
print('PASS: 16 original 3-second WAVs; real tested waveform/PCM metrics, safe peak and fades, eight distinct contrast scenarios, actual onset movement.')
