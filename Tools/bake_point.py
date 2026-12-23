"""Bake the showcase root, gait and stereo mix from a single contact timeline."""
from pathlib import Path
import re, wave
import numpy as np
from scipy.interpolate import make_interp_spline
from scipy.signal import butter,sosfilt,fftconvolve
base=Path('Game/Assets/FeatherLine')
out=base/'Resources'
beats=np.array([list(map(float,row.replace('f','').split(','))) for row in re.findall(r'new Beat\((.*?)\)',(base/'Feature.cs').read_text())])
hz=120
duration=20.5
times=np.arange(round(duration*hz)+1)/hz
jumps=[(9.52,.23),(17.47,.34)]
def mark(i):
    t,x,y,z,h=beats[i]
    d=1 if i%2==0 else -1
    return (t,x*d-(-.04 if i==0 else .32 if y>2 else .47),z*d-(.18 if y>2 else .69))
def route(side):
    # Intermediate recovery points follow the incoming line. Only the take-off
    # and landing bracket a ballistic segment, with constant lateral velocity.
    if side==0:
        keys=[mark(0),mark(2),(5.56,.15,-3.79),mark(4),
              (8.14,.16,-3.37),mark(6),mark(8),(12.72,-.64,-3.39),
              mark(10), (15.92,-.02,-3.67),mark(12),(19.78,.55,-3.56)]
    else:
        keys=[(1.53,.72,-3.14),mark(1), (4.12,.66,-3.72),mark(3),
              (6.83,-.06,-3.9),mark(5),mark(7),(11.49,.12,-3.77),
              mark(9),(14.44,.31,-3.92),mark(11),(17.32,.03,-4.25),(18.47,-1.55,-3.87),(19.9,-1.31,-3.81)]
    def fit(keys):
        t,*p=np.array(keys).T
        zero=[(1,[0,0]),(2,[0,0])]
        return make_interp_spline(t,np.column_stack(p),k=5,bc_type=(zero,zero))(np.clip(times,t[0],t[-1]))
    if side:return fit(keys)
    path=np.empty((len(times),2))
    for start,stop in [(0,5),(5,10),(10,11)]:
        part=keys[start:stop+1]
        # Compute C2 boundary conditions for each flight.
        bounds=[]
        for k in (0,-1):
            at,x,z=part[k]
            dt=next(((2*height/9.81)**.5 for t,height in jumps if t==at),0)
            vel=np.array([.23,-.22]) if dt else np.zeros(2)
            bounds.append([(1,vel),(2,np.zeros(2))])
            if dt:
                flying=abs(times-at)<=dt
                path[flying]=[x,z]+(times[flying,None]-at)*vel
                sign=1 if k==0 else -1
                part[k]=(at+sign*dt,*(np.array([x,z])+sign*dt*vel))
        t,*p=np.array(part).T
        active=(times>=t[0])&(times<=t[-1])
        path[active]=make_interp_spline(t,np.column_stack(p),k=5,bc_type=bounds)(times[active])
    path[times<keys[0][0]]=keys[0][1:]
    path[times>keys[-1][0]]=keys[-1][1:]
    return path
events=[]
def gait(side):
    p=route(side)
    v=np.gradient(p,axis=0)*hz
    speed=np.linalg.norm(v,axis=1)
    accel=np.linalg.norm(np.gradient(v,axis=0)*hz,axis=1)
    for a,b in [(0,20.5),(4,5.6),(9,10.6)]:
        mask=(times>=a)&(times<=b)
        print(side,a,b,'v/a max',round(max(speed[mask]),2),round(max(accel[mask]),2))
    for i in range(side,len(beats)-1,2):
        t,x,z=mark(i)
        assert np.linalg.norm(p[round(t*hz)]-[x,z])<.025
    cadence=speed/(.41+.119*speed)
    if not side:
        for t,h in jumps:
            dt=(2*h/9.81)**.5
            cadence[abs(times-t)<dt]=0
            events.append((t+dt,0,p[round((t+dt)*hz),0],4.7,True))
    phase=np.cumsum(cadence)/hz
    for k in np.where(np.diff(np.floor(phase))>0)[0]+1:
        if not side and any(abs(times[k]-t)<(2*h/9.81)**.5+.105 for t,h in jumps):continue
        events.append((times[k],side,p[k,0],speed[k],False))
    return np.column_stack((p,v,phase*np.pi))
motion=np.stack([gait(0),gait(1)]).astype('<f4')

assert np.max(np.linalg.norm(motion[:,:,2:4],axis=-1))<4.5
if '--sound-only' not in __import__('sys').argv:motion.tofile(out/'Footwork.bytes')
rate=44100
rng=np.random.default_rng(925)
def clock(d):return np.arange(round(d*rate))/rate
mix=np.zeros((round(duration*rate),2))
def noise(t,lo,hi):
    a=sosfilt(butter(3,[lo,hi],btype='band',fs=rate,output='sos'),rng.normal(size=len(t)))
    return a/a.std()
def wavelet(t,f):return np.sin(2*np.pi*t*f)
def put(at,x,pan):
    i=round(at*rate)
    n=min(len(x),len(mix)-i)
    if n>0:mix[i:i+n]+=x[:n,None]*np.sqrt([1-pan,1+pan])
for i,(at,x,y,z,arc) in enumerate(beats[:-1]):
    power=[.32,.54,.83,.39,.29,.54,1.1,.49,.56,.47,.61,.6,1.22][i]
    t=clock(.26)
    contact=noise(t,1450,10600)*np.exp(-355*t)*.37+noise(t,340,2200)*np.exp(-92*t)*.25
    for f,g in [(244,.28),(936,.21),(1292,.18),(2250,.09)]:
        contact+=wavelet(t,f*rng.uniform(.93,1.07))*np.exp(-t*(48+f*.022))*g
    put(at,contact*power,x*.18)
    t=clock(.162);put(at-.129,noise(t,395,3940)*np.sin(t*19.39)**3*power*.054,x*.18)
from scipy.io import wavfile
def recorded(name):
    sampleRate,data=wavfile.read(out/'ArcAudio'/(name+'.wav'))
    assert sampleRate==rate
    return data.astype(np.float64)/32768
steps=[recorded('Foot'+str(i)) for i in range(8)]
for j,(at,side,x,speed,landing) in enumerate(sorted(events)):
    strength=(.084+.068*min(1,speed/4))*(.55 if side else 1)
    put(at-.019,steps[(j*3+side)%8]*strength*(1.55 if landing else 1),x*(-.16 if side else .22))
t=clock(.14)
for i in range(3):put(18.02+.149*i,.12*.41**i*(noise(t,460,2670)+wavelet(t,276))*np.exp(-49*t),.3)
# Early reflections from the arena, without a continuous noise floor.
t=clock(duration)
for c in range(2):
    wet=clock(.93)
    ir=noise(wet,270,5100)*np.exp(-6*wet)*.002
    ir[:1050]=0;ir[1610+61*c]=.097;ir[2780-75*c]=.065
    mix[:,c]+=fftconvolve(mix[:,c],ir)[:len(t)]
start=round(18.13*rate)
mix[start:]+=recorded('CheerA')[:len(mix)-start]*.77
mix+=recorded('HalfCourt')[:len(mix)]*.21
mix=np.tanh(mix*1.06)*np.minimum(1,np.minimum(t*8,(duration-t)*2.4))[:,None]
tail=mix[round(18.35*rate):round(20*rate)]
print('footfalls',len(events),'applause RMS/peak',np.sqrt(np.mean(tail**2)),np.max(abs(tail)))
with wave.open(str(out/'FinalPoint.wav'),'wb') as f:
    f.setparams((2,2,rate,0,'NONE','NONE'));f.writeframes((mix*31000).astype('<i2').tobytes())
