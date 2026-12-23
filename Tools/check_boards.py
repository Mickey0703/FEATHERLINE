"""Compare temporal aliasing in three unobstructed board regions during the native demo.
Run from the project root with two MP4 paths, using NumPy and OpenCV."""
import sys,re
from pathlib import Path
import cv2
import numpy as np
base=Path("Game/Assets/FeatherLine")
track=np.fromfile(base/"Resources/Footwork.bytes","<f4").reshape(2,-1,5)[0]
beats=np.array([[float(x.replace('f','')) for x in s.split(',')] for s in re.findall(r"new Beat\((.*?)\)",(base/'Feature.cs').read_text())])
def pos(t):
    k=t*120
    a=int(k)
    return track[a,:2]*(1-k+a)+track[a+1,:2]*(k-a)
def height(t):
    i=np.clip(np.searchsorted(beats[:,0],t),1,len(beats)-1)
    a,b=beats[i-1:i+1]
    u=np.clip((t-a[0])/(b[0]-a[0]),0,1)
    return a[2]+(b[2]-a[2])*np.log1p(1.35*u)/.8544153+4*a[4]*u*(1-u)
def normalize(p):return p/np.linalg.norm(p)
def project(t,points):
    x,z=(pos(t-.24)+2*pos(t-.12)+pos(t))*.25
    high=sum(max(0,height(t+i*.068)-2.6) for i in range(-5,6))/11
    eye=np.array([.94+.44*x,2.27+.14*high,-9.34+.36*(z+3.3)-.39*high])
    forward=normalize(np.array([.25*x,.49+high*.73,-1.2])-eye)
    right=normalize(np.cross([0,1,0],forward));up=np.cross(forward,right)
    focal=1000/np.tan(np.radians(22+high*1.5))
    d=points-eye
    return np.stack([1599.5+focal*(d@right)/(d@forward),999.5-focal*(d@up)/(d@forward)],-1).astype(np.float32)
u,v=np.meshgrid(np.linspace(-.45,.45,148),np.linspace(.45,-.45,52))
ones=np.ones_like(u)
panels=np.array([np.stack([5.05*ones,.39+.73*v,-2.19*u],-1),
                 np.stack([5.05*ones,.39+.73*v,4.44-2.19*u],-1),
                 np.stack([5.05*ones,.39+.73*v,2.22-2.19*u],-1)])
frames=range(144,1008)
maps=[project(i/60,panels).reshape(-1,u.shape[1],2) for i in frames]
def test(file):
    cap=cv2.VideoCapture(str(file))
    assert int(cap.get(cv2.CAP_PROP_FRAME_WIDTH))==3200 and int(cap.get(cv2.CAP_PROP_FRAME_HEIGHT))==2000
    cap.set(cv2.CAP_PROP_POS_FRAMES,frames.start)
    shots=[]
    for j,m in enumerate(maps):
        ok,pic=cap.read()
        assert ok
        small=cv2.remap(pic,m,None,cv2.INTER_LINEAR)

        shots.append(cv2.cvtColor(small,cv2.COLOR_BGR2GRAY).reshape(panels.shape[:-1]))
    cap.release()
    rgb=np.array(shots,dtype=np.float32)
    good=np.array([((m[...,0]>1)&(m[...,0]<3199)&(m[...,1]>1)&(m[...,1]<1999)).reshape(panels.shape[:-1]).all((1,2)) for m in maps])
    stable=good[1:-1]&good[2:]&good[:-2]
    residual=np.abs(np.diff(rgb,2,axis=0)).mean((2,3))
    contrast=rgb[1:-1].std((2,3))
    for k in range(3):
        a=residual[:,k][stable[:,k]]
        print(file,k,len(a),'median/p95 gray',np.round(np.percentile(a,[50,95]),3),'contrast',round(float(np.median(contrast[:,k][stable[:,k]])),2))
for file in sys.argv[1:]:test(file)
