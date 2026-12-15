"""Original electronic score and cleaned CC0 sports recordings for Arc."""
from pathlib import Path
import numpy as np
from scipy.signal import butter,sosfilt
from scipy.io import wavfile
import subprocess
base=Path('Game/Assets/Featherline/Resources/ArcAudio')
base.mkdir(exist_ok=True)
rate=44100
rng=np.random.default_rng(7703)
def norm(data,peak):
    return data*(peak/np.max(np.abs(data)))
def write(label,data):
    assert np.max(abs(data))<1
    wavfile.write(base/(label+'.wav'),rate,np.round(data*32767).astype('<i2'))
    print(label,'peak/rms dB',np.round(20*np.log10([abs(data).max(),np.mean(data*data)**.5]),1))
def filt(x,lo,hi):
    return sosfilt(butter(3,(lo,hi),btype='bandpass',fs=rate,output='sos'),x,axis=0)
def source(id):
    path=Path('Audio/ArcSource')/(str(id)+'.mp3')
    return np.frombuffer(subprocess.check_output(['ffmpeg','-loglevel','error','-i',str(path),'-ac','2','-ar',str(rate),'-f','f32le','-']),'<f4').reshape(-1,2)
def take(x,t,length,attack,release):
    y=x[round(rate*t):round(rate*t)+round(rate*length)].copy()
    n=np.arange(len(y))/rate
    env=np.sin(np.clip(np.minimum(n/attack,(len(y)/rate-n)/release),0,1)*np.pi/2)**2
    return y*env.reshape((-1,)+(1,)*(y.ndim-1))
crowd=filt(source(430046),190,11500)
arena=filt(source(397434),220,10200)
for name,src,start,duration,peak in [
    ('ClapsA',crowd,12.86,1.65,.62),('ClapsB',crowd,13.6,1.85,.68),
    ('CheerA',crowd,0,2.65,.78),('CheerB',arena,1.2,2.84,.68),('Final',arena,.1,5.46,.81)]:
    write(name,norm(take(src,start,duration,.095,.5 if duration<2 else .88),peak))
steps=filt(source(273374).mean(axis=1),80,5500)
for i,at in enumerate([1.61,2.95,7.81,8.63,9.35,10.88,12.38,16.05]):
    wav=take(steps,at-.022,.138,.006,.068)
    write('Foot'+str(i),norm(wav,.60))
# 32 bars in D minor, 120 BPM, with wrapped delays at the loop seam.
track=np.zeros((rate*64,2))
def put(beat,x,pan=0):
    idx=(np.arange(len(x))+round(beat*rate/2))%len(track)
    track[idx]+=x[:,None]*np.sqrt([1-pan,1+pan])
def time(seconds):return np.arange(round(seconds*rate))/rate
def tone(beat,midi,dur,gain,kind,pan=0):
    t=time(dur);f=440*2**((midi-69)/12)
    a=2*np.pi*f*t
    tail=np.clip((dur-t)/.062,0,1)
    if kind=='pluck':
        x=np.sin(a+1.36*np.sin(2*a)*np.exp(-12*t))+.27*np.sin(a*2.004)+.16*np.sin(a*3.997)
        x*=np.exp(-4.5*t)*(1-np.exp(-320*t))
    elif kind=='key':
        x=np.sin(a+.39*np.sin(2*a)*np.exp(-2*t))+.28*np.sin(a*2.001)+.08*np.sin(a*4.01)
        x*=np.exp(-2.3*t)*(1-np.exp(-160*t))
    elif kind=='pad':
        x=sum(np.sin(k*a+np.sin(4*t)*.24)/k for k in [1,1.006,2,2.99,4.012])
        x*=np.sin(np.pi*t/dur)**1.6
    else:
        x=np.tanh(1.24*np.sin(a)+.39*np.sin(2*a)+.12*np.sin(3*a))
        x*=np.exp(-3.6*t)*np.minimum(t*86,1)
    x*=tail*gain
    put(beat,x,pan)
    if kind in ['key','pluck']:
        put(beat+.75,x*.21,-.57);put(beat+1.5,x*.10,.6)
chords=[(38,[53,57,60,64]),(34,[53,57,60,62]),(41,[53,57,60,67]),(36,[52,55,60,62]),
        (38,[53,57,60,65]),(34,[50,53,57,60]),(43,[55,58,62,65]),(36,[52,55,60,64])]
lead=[[81,79,77,76,74],[72,74,77,81,79],[77,76,72,69,72],[74,76,79,76,72],
      [81,84,86,84,81],[77,74,72,74,77],[79,77,74,70,74],[76,79,84,81,76]]
for bar in range(32):
    b=4*bar;root,ch=chords[bar%8];part=bar//8
    for j,n in enumerate(ch):
        tone(b-.26,n,2.52,.023,'pad',[-.55,.46,-.34,.38][j])
        tone(b+.014*j,n,1.4,.048,'key',.25-j*.17)
    for beat,off in [(0,0),(1.5,0),(2.5,12),(3.25,7)]:
        if part!=2 or beat in (0,2.5): tone(b+beat,root+off,.49,.175,'bass')
    if part!=2:
        for j,tick in enumerate([.5,1.25,1.75,2.25,2.75,3.5]):
            tone(b+tick,ch[[2,1,3,0,2,1][j]]+(12 if j in (1,4) else 0),.6,.045,'pluck',(-1)**j*.52)
    if part in (1,3) or bar in (0,1,4,5,22,23):
        for tick,n in zip([0,.75,1.5,2.5,3.25],lead[bar%8]):
            tone(b+tick,n,1,.072,'pluck',.05)
    if part==2 and bar<22:continue
    for tick in ([0,1.5,2,3.5] if bar%2 else [0,1,2,3]):
        t=time(.39)
        x=np.sin(2*np.pi*(56*t+2.65*(1-np.exp(-39*t))))*np.exp(-14*t)*np.minimum(t*720,1)
        put(b+tick,x*.36)
    for tick in [1,3]:
        t=time(.24)
        x=filt(rng.standard_normal(len(t)),1200,7200)
        put(b+tick,(x*.19+.12*np.sin(t*1130))*np.exp(-24*t)*np.minimum(t*1000,1))
    for j in range(8):
        t=time(.13)
        x=filt(rng.standard_normal(len(t)),6400,14400)*np.exp(-t*(84 if j%2==0 else 39))
        put(b+j*.5,x*(.045 if j%2==0 else .09),.31*(-1)**j)
track=track-track.mean(axis=0)
write('HalfCourt',norm(np.tanh(track*1.58),.78))
