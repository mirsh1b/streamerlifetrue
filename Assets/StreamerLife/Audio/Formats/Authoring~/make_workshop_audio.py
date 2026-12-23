"""Original synthetic test fragments for Streamer Life. No microphone, recordings, AI API or samples.
All 24 kHz mono PCM files use a deliberately quiet monitoring ceiling. Diagnostics come from
that same waveform / documented synthetic pre-monitoring signal, not guessed UI statistics.
"""
from pathlib import Path
import hashlib, json, math, sys, wave
import numpy as np

RATE=24000
SECONDS=3.0
T=np.arange(int(SECONDS*RATE),dtype=np.float64)/RATE

def envelope(start, end, attack=.018, release=.06):
 return np.minimum(np.clip((T-start)/attack,0,1),np.clip((end-T)/release,0,1))
def db(a): return float(round(20*math.log10(max(1e-6,float(a))),1))
def rms(x): return float(np.sqrt(np.mean(np.square(x))))
def tone(freq, start, end, amp, release=.07):
 return amp*np.sin(2*np.pi*freq*(T-start))*envelope(start,end,.014,release)
def normalized(x,peak): return x*peak/max(float(np.max(np.abs(x))),1e-10)

def vocal(token=0,tiny_tail=True):
 # This is intentionally a fictional syllable-like three-note electronic voice check, not
 # impersonation or speech. Distinct formant bands and time-varying harmonic envelopes.
 sig=np.zeros_like(T)
 specs=[(.35,.91,116+token*9,650,1250,2350),(1.04,1.52,132+token*7,430,1680,2350),(1.68,2.30,108+token*6,530,1550,2700)]
 for start,end,f0,f1,f2,f3 in specs:
  local=T-start; phase=2*np.pi*(f0*local+.9*local*local)+.08*np.sin(2*np.pi*4.6*local)
  s=np.zeros_like(T)
  for n in range(1,34):
   f=n*f0; amp=(.40*np.exp(-((f-f1)/240)**2)+.55*np.exp(-((f-f2)/340)**2)+.26*np.exp(-((f-f3)/430)**2)+.10)/n**.62
   s+=amp*np.sin(n*phase+.046*n*n)
  sig+=s*envelope(start,end,.042,.105)
 sig=normalized(sig,.43)
 if tiny_tail:sig+=tone(498,2.45,2.72,.071,.06)
 return sig

def noise(seed,level):
 gen=np.random.default_rng(seed); white=gen.normal(0,1,T.shape); shaped=np.convolve(white,np.ones(6)/6,'same')
 return normalized(shaped,.4)*level+level*.069*np.sin(2*np.pi*150*T)+level*.038*np.sin(2*np.pi*290*T)

def lp(x,hz):
 f=np.fft.rfftfreq(len(x),1/RATE);return np.fft.irfft(np.fft.rfft(x)/np.sqrt(1+(f/hz)**8),len(x))
def jingle(at):
 return tone(660,at,at+.18,.115)+tone(880,at+.14,at+.37,.11)+tone(1320,at+.29,at+.52,.075)

def pair(k,s,o):
 # o=0: objectively better against the stated objective. o=1: measurable fault.
 base=vocal(s); raw=base.copy(); clip_ratio=0.; ref_delay=0; overlap=0; extra_peak=0.
 if k=='noise' and s==0:
  raw=base+noise(41,.055 if o==0 else .44)
 elif k=='noise' and s==1:
  raw=base+noise(82,.045)
  if o:raw*=1-envelope(2.40,2.92,.025,.025)
 elif k=='gain' and s==0:
  headroom=base*(1.05 if o==0 else 5.2)
  clip_ratio=float(np.mean(np.abs(headroom)>1))*100
  raw=np.clip(headroom,-1,1)*(.46 if o else .92)
 elif k=='gain' and s==1:
  raw=base*(1.02 if o==0 else .17)
 elif k=='timing':
  # Programme voice ends 2.30s. For scenario 1 a separate cue target lives at .35s
  # and the response should begin within 100ms. That scenario uses only a prelude.
  if s==0:
   at=2.44 if o==0 else 1.94
   raw=vocal(0,False)+jingle(at);overlap=max(0, min(2.30,at+.52)-max(1.68,at))*1000
  else:
   raw=tone(480,.35,.45,.12,.02)
   at=.40 if o==0 else 1.12
   raw+=jingle(at);ref_delay=(at-.35)*1000
 elif k=='clarity' and s==0:
  raw=base if o==0 else lp(base,570)
 elif k=='clarity' and s==1:
  raw=base+tone(4980,1.07,1.50,.021 if o==0 else .23,.035)+tone(5400,1.72,2.28,.02 if o==0 else .19,.045)
 else: raise ValueError((k,s,o))
 # Smooth monitor starts/ends to avoid click transients. Max 0.62 peak even for simulated clipping.
 raw*=envelope(0,SECONDS,.012,.02)
 monitor=raw*min(1.0,.62/max(float(np.max(np.abs(raw))),1e-8))
 sample=np.round(monitor*32767).astype('<i2')
 checked=sample.astype(np.float64)/32767
 # RMS in quiet lead-in and final reference tail; actual energy distribution from PCM.
 lead=checked[(T>.055)&(T<.25)];tail=checked[(T>2.51)&(T<2.65)]
 spec=np.abs(np.fft.rfft(checked*np.hanning(len(checked))))**2;freq=np.fft.rfftfreq(len(checked),1/RATE)
 ratio=lambda lo,hi:round(float(100*spec[(freq>=lo)&(freq<hi)].sum()/max(spec.sum(),1e-20)),1)
 rows=np.array_split(checked,48); bands=[round(float(np.max(np.abs(r))),4) for r in rows]
 metrics={'id':f'{k}{s}_{o}','seconds':SECONDS,'peakDb':db(np.max(np.abs(checked))),'rmsDb':db(rms(checked)),
 'leadDb':db(rms(lead)),'tailDb':db(rms(tail)),'sourceClippedPercent':round(clip_ratio,1),
 'overlapMs':round(overlap),'delayMs':round(ref_delay),'speechBandPercent':ratio(650,3200),'highBandPercent':ratio(4000,8000),'wave':bands}
 return sample,metrics

def build(root):
 root.mkdir(parents=True,exist_ok=True);records=[]
 for k in ('noise','gain','timing','clarity'):
  for s in range(2):
   for o in range(2):
    sample,m=pair(k,s,o);fn=root/(m['id']+'.wav')
    with wave.open(str(fn),'wb') as w:w.setparams((1,2,RATE,len(sample),'NONE','not compressed'));w.writeframes(sample.tobytes())
    m['sha256']=hashlib.sha256(fn.read_bytes()).hexdigest();records.append(m)
 (root/'WorkshopAudioMetrics.json').write_text(json.dumps({'clips':records},ensure_ascii=False,indent=2)+'\n')
 return records

if __name__=='__main__':
 for r in build(Path(sys.argv[1])):print(r['id'],r['peakDb'],r['rmsDb'],r['leadDb'],r['tailDb'],r['sourceClippedPercent'],r['overlapMs'],r['delayMs'],r['speechBandPercent'],r['highBandPercent'])
