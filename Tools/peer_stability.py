"""Run the room probes through an isolated local WebSocket relay.

Install websockets in the Python environment or Builds/PeerRegression/deps.
Usage: python -B Tools/peer_stability.py LABEL Builds/SuperResolution
Optional: --mapped, --no-capture, --hitch, --long-hitch, --drop.
A direct test must finish and rematch on P2P without a fallback before FRIEND_OK.
The long-hitch and explicit-drop scenarios instead require successful relay recovery.
"""
import argparse,asyncio,os,sys,threading,subprocess as sp,time
from pathlib import Path
sys.path.insert(0,str(Path.cwd()/'Builds'/'PeerRegression'/'deps'))
sys.path.insert(0,str(Path.cwd()/'Tools'))
from websockets.asyncio.server import serve
from websockets.exceptions import ConnectionClosed
from peer_wan import Wan
p=argparse.ArgumentParser()
p.add_argument('label')
p.add_argument('folder')
p.add_argument('--mapped',action='store_true')
p.add_argument('--drop',action='store_true')
p.add_argument('--no-capture',action='store_true')
p.add_argument('--hitch',action='store_true')
p.add_argument('--long-hitch',action='store_true')
args=p.parse_args()
base=Path.cwd()/'Builds'/'PeerRegression'
base.mkdir(parents=True,exist_ok=True)
folder=Path(args.folder).resolve()
links={}
lab=Wan("stable",4,0,0) if args.mapped else None
stop=threading.Event()
def mapping():
 while not stop.is_set():lab.tick()
async def relay(ws):
 role='host' if '/host/' in ws.request.path else 'guest'
 other='guest' if role=='host' else 'host'
 links[role]=ws
 try:
  if role=='host':await ws.send('WAIT')
  else:
   for sock in list(links.values()):await sock.send('RELAY')
  async for data in ws:
   if isinstance(data,bytes):await links[other].send(data)
 except ConnectionClosed:pass
def start(role):
 info=sp.STARTUPINFO()
 info.dwFlags |= sp.STARTF_USESHOWWINDOW
 info.wShowWindow=0
 env=os.environ.copy()
 flags=['--mapped-only'] if lab else []
 if lab:env['FL_LAB_'+role.upper()]=lab.servers(role.upper())
 if args.drop and role=='host':flags.append('--drop-peer')
 if args.no_capture:flags.append('--no-room-capture')
 if args.hitch:flags.append('--peer-hitch')
 if args.long_hitch:flags.append('--peer-hitch-long')
 log=base/(args.label+'-'+role+'.log')
 return sp.Popen([str(folder/'FeatherLine.exe'),'--friend-'+role+'-check','--local-relay',*flags,'-screen-fullscreen','0','-screen-width','960','-screen-height','600','-logFile',str(log)],startupinfo=info,cwd=folder,env=env),log
async def main():
 if lab:threading.Thread(target=mapping,daemon=True).start()
 jobs=[]
 try:
  async with serve(relay,'127.0.0.1',8787,compression=None):
   invite=folder/'probe.invite'
   stamp=invite.stat().st_mtime_ns if invite.exists() else 0
   jobs.append(start('host'))
   for _ in range(600):
    if invite.exists() and invite.stat().st_mtime_ns!=stamp:break
    if jobs[0][0].poll() is not None:raise RuntimeError('host exited')
    await asyncio.sleep(.05)
   else:raise RuntimeError('invite timeout')
   jobs.append(start('guest'))
   deadline=time.monotonic()+105
   while any(q.poll() is None for q,_ in jobs) and time.monotonic()<deadline:await asyncio.sleep(.1)
 finally:
  for q,_ in jobs:
   if q.poll() is None:q.terminate();q.wait()
  stop.set()
  if lab:lab.close()
 ok=len(jobs)==2
 for q,f in jobs:
  lines=f.read_text(encoding='utf8',errors='replace').splitlines()
  print(f.name,q.returncode)
  for line in lines:
   if line.startswith(('ROOM_PATH','P2P_RELAY','FRIEND_RALLY','FRIEND_OK','PEER_STALL','PEER_DIAG','PEER_CAPTURE','PEER_HITCH','P2P_ECHO','FRIEND_FAILED')):print(line)
  expected='relay=True' if (args.drop or args.long_hitch) else 'relay=False'
  lines=lines[:next((i+1 for i,l in enumerate(lines) if l.startswith('FRIEND_OK')),len(lines))]
  ok &= q.returncode==0 and any('ROOM_PATH P2P' in l for l in lines) and any('FRIEND_OK '+expected in l for l in lines) and (args.drop or args.long_hitch or not any(l.startswith('P2P_RELAY') for l in lines))
 print('DIRECT_STABILITY',ok,flush=True)
 return ok
raise SystemExit(0 if asyncio.run(main()) else 1)
