"""Rebuild Wu's head, eyes and four deformable limb surfaces from CC0 inputs.
See Docs/WU.md for the source layout. Requires NumPy. No network access.
"""
from pathlib import Path
import numpy as np
d=Path('Scratch/Rig')
def obj(name):
 vs=[];uv=[];groups={};g=''
 for l in (d/(name+'.obj')).read_text().splitlines():
  if l.startswith('v '):vs.append(list(map(float,l.split()[1:4])))
  if l.startswith('vt '):uv.append(list(map(float,l.split()[1:3])))
  if l.startswith('g '):g=l[2:]
  if l.startswith('f '):groups.setdefault(g,[]).append([tuple(int(q)-1 for q in k.split('/')[:2]) for k in l.split()[1:]])
 return np.array(vs),np.array(uv),groups
orig,uv,groups=obj('base')
v=orig.copy()
for f,fac in [('macro',1),('muscle',.68)]:
 data=np.loadtxt(d/(f+'.target'))
 v[data[:,0].astype(int)]+=data[:,1:]*fac
def joint(s):
 return v[np.unique([p[0] for face in groups['joint-'+s] for p in face])].mean(0)
import struct,re,json,shutil
out=Path('Game/Assets/FeatherLine/Resources/Wu')
out.mkdir(exist_ok=True)
def faces_for(mask):
 return [f for f in groups['body'] if all(mask[i] for i,_ in f)]
def save(name,points,tex,faces):
 pairs={};tris=[]
 for face in faces:
  ids=[pairs.setdefault(q,len(pairs)) for q in face]
  for j in range(1,len(ids)-1):tris.extend((ids[0],ids[j],ids[j+1]))
 a,b=np.array(list(pairs)).T
 pos=points[a]
 print(name,len(pairs),len(tris)//3,pos.min(0).round(3),pos.max(0).round(3))
 with open(out/(name+'.bytes'),'wb') as fp:
  fp.write(struct.pack('<ii',len(pairs),len(tris)))
  np.column_stack((pos,tex[b])).astype('<f4').tofile(fp)
  np.array(tris,dtype='<i4').tofile(fp)
def smooth(points,uv,faces):
 # Split each quad about shared edge midpoints; smooth only the 3D rings, retaining UV seams.
 pos=list(points);tex=list(uv);out=[];edges={};seams={};adj={}
 for f in faces:
  middle=len(pos),len(tex)
  pos.append(np.mean([points[i] for i,_ in f],axis=0))
  tex.append(np.mean([uv[i] for _,i in f],axis=0))
  mids=[]
  for (a,x),(b,y) in zip(f,f[1:]+f[:1]):
   e=min(a,b),max(a,b);r=min(x,y),max(x,y)
   if e not in edges:
    edges[e]=len(pos);pos.append((points[a]+points[b])*.5)
   if r not in seams:
    seams[r]=len(tex);tex.append((uv[x]+uv[y])*.5)
   mids.append((edges[e],seams[r]))
  for k,q in enumerate(f):
   new=[q,mids[k],middle,mids[k-1]]
   out.append(new)
   for (a,_),(b,_) in zip(new,new[1:]+new[:1]):
    adj.setdefault(a,set()).add(b);adj.setdefault(b,set()).add(a)
 p=np.array(pos)
 idx=np.array(list(adj))
 aa,bb=np.array([(a,b) for a in adj for b in adj[a]]).T
 count=np.bincount(aa)[idx,None]
 for step in [.48,.43]:
  avg=np.column_stack([np.bincount(aa,weights=p[bb,i])[idx] for i in range(3)])/count
  p[idx]+=step*(avg-p[idx])
 return p,np.array(tex),out
def head(p):
 q=(p-[0,6.95,.428])*[.114,.109,.11]
 q[:,0]*=1+.035*np.exp(-((p[:,1]-6.34)/.25)**2)
 return q
coords=head(v)
blend=np.clip((6-v[:,1])/.55,0,1)*np.clip((1.36-v[:,2])/.41,0,1)
coords[:,1]-=blend*.079
coords[:,0]*=1-.19*blend
coords[:,2]+=blend*.008
save('Face',*smooth(coords,uv,faces_for(v[:,1]>5.51)))
for objname,alias in [('short01','Hair'),('eyebrow001','Brows'),('high-poly','Eyes')]:
 data=(d/(objname+'.mhclo')).read_text()
 x,t,g=obj(objname)
 rows=data.split('verts 0')[1].strip().splitlines()[:len(x)]
 scale=[]
 for j,axis in enumerate('xyz'):
  a,b,n=re.search(axis+r'_scale (\d+) (\d+) ([.\d]+)',data).groups()
  scale.append(abs(v[int(a),j]-v[int(b),j])/float(n))
 for i,line in enumerate(rows):
  q=line.split()
  if len(q)==1:x[i]=v[int(q[0])]
  else:x[i]=np.array(q[3:6],float)@v[np.array(q[:3],int)]+np.array(q[6:9],float)*scale
 save(alias,head(x),t,g[''])
for filename,new in [('young_lightskinned_male_diffuse3','Complexion'),('short01_diffuse','Crop'),('eyebrow001','Brow'),('brown_eye','Iris')]:
 shutil.copyfile(d/(filename+'.png'),out/(new+'.png'))
def unit(a):return a/np.linalg.norm(a)
weights=json.loads((d/'weights').read_text())['weights']
for isArm,names,prefix in [(True,['l-shoulder','l-elbow','l-hand'],'arm'),(False,['l-upper-leg','l-knee','l-ankle'],'leg')]:
 a,j,b=map(joint,names)
 up=unit(j-a);low=unit(b-j)
 # Express the surface as a longitudinal parameter plus offsets in the joint bend frame.
 side=unit(np.cross(up,low))
 u=(v-j)@unit(up+low)
 w=np.clip(.5+u/1.6,0,1)
 axis=up+(low-up)*w[:,None]
 axis/=np.linalg.norm(axis,axis=1)[:,None]
 radius=(v-j)@side
 depth=np.sum((v-j)*np.cross(side,axis),axis=1)
 t=np.where(u<0,(v-j)@up/np.linalg.norm(j-a),(v-j)@low/np.linalg.norm(b-j))
 wt=np.zeros(len(v))
 for key,arr in weights.items():
  if key.endswith('.L') and (prefix in key or (isArm and key.startswith('wrist'))):
   for i,amount in arr:wt[i]+=amount
 mask=(np.arange(len(v))<13380)&(wt>.20)&(t>-.73)&(t<(.994 if isArm else .8))
 scale=.106 if isArm else .103
 coords=np.column_stack([radius*scale,t,depth*scale])
 # Recenter each muscle cross-section on the game's two-bone IK chain.
 for k in [0,2]:
  grid=np.linspace(-.7,.98,27)
  centers=[]
  for tk in grid:
   band=coords[mask&(abs(t-tk)<.113),k]
   centers.append((band.max()+band.min())/2 if len(band) else centers[-1])
  coords[:,k]-=np.interp(t,grid,centers)
 coords[:,[0,2]]*=1.12 if isArm else .97
 coords[:,1]=np.where(u<0,u/np.linalg.norm(j-a),u/np.linalg.norm(b-j))
 coords[:,1]=np.clip(coords[:,1],-.86,1)
 save('Arm' if isArm else 'Leg',*smooth(coords,uv,faces_for(mask)))
