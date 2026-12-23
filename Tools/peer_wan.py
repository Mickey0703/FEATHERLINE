"""Run the two Windows room probes on a controlled datagram path. No OS routing changes."""
import argparse
import heapq
import os
from pathlib import Path
import random
import re
import select
import socket
import statistics
import struct
import subprocess
import time
import zlib

COOKIE = 0x2112A442
BASE = Path(__file__).resolve().parents[1] / 'Builds'


def launch(folder, profile, role, env):
    log = BASE / ('PeerWAN-' + profile + '-' + role + '.log')
    flags = {'ipv6':['--v6-only'],'dual':['--drop-peer']}.get(profile,['--mapped-only'])
    si = subprocess.STARTUPINFO()
    si.dwFlags |= subprocess.STARTF_USESHOWWINDOW
    si.wShowWindow = 0
    cmd = [str(folder/'FeatherLine.exe'), '--friend-' + role + '-check', '--public-relay',
           *flags, '-screen-fullscreen', '0', '-screen-width', '960', '-screen-height', '600',
           '-logFile', str(log)]
    return subprocess.Popen(cmd, cwd=folder, env=env, startupinfo=si), log


def exercise(profile, lab=None):
    folder = BASE / 'PeerWAN'
    invite = folder / 'probe.invite'
    stamp = invite.stat().st_mtime_ns if invite.exists() else 0
    env = os.environ.copy()
    for role in ['HOST','GUEST']:
        key = 'FL_LAB_' + role
        env.pop(key, None)
        if lab:
            env[key] = lab.servers(role)
    jobs = [launch(folder, profile, 'host', env)]
    start = time.monotonic()
    while time.monotonic() - start < 110:
        if lab:
            lab.tick()
        else:
            time.sleep(.04)
        if len(jobs)==1 and invite.exists() and invite.stat().st_mtime_ns != stamp and invite.stat().st_size==6:
            jobs.append(launch(folder,profile,'guest',env))
        if all(p.poll() is not None for p,_ in jobs):
            break
    success = len(jobs)==2
    for p,log in jobs:
        lines = log.read_text(encoding='utf8',errors='replace').splitlines()
        rtts = [int(s.split()[1]) for s in lines if re.match(r'^PEER_RTT [1-9]', s)]
        print(log.name, 'exit', p.poll(), 'RTT median',statistics.median(rtts) if rtts else None)
        for line in lines:
            if re.match('^(P2P_|PEER_ICE|ROOM_PATH|FRIEND_RALLY|FRIEND_POINT|FRIEND_OK|FRIEND_FAILED|ROOM_CAUSE)',line):
                print(' ',line)
        success &= p.poll()==0 and any('FRIEND_OK' in line for line in lines)
        if profile=='dual':
            success &= 'ROOM_PATH P2P' in lines and any('P2P_RELAY recovery=True' in s for s in lines)
        if lab:
            want_relay=profile=='symmetric'
            success &= any('FRIEND_OK relay='+str(want_relay) in line for line in lines)
    return success

class Wan:
    """Two independent UDP address translators. No forwarding to arbitrary destinations."""
    def __init__(self, profile, delay, jitter, loss):
        self.profile,self.delay,self.jitter,self.loss = profile,delay,jitter,loss
        with socket.socket(socket.AF_INET,socket.SOCK_DGRAM) as route:
            route.connect(('162.159.207.0',3478))  # route selection only; no packet sent
            self.ip=route.getsockname()[0]
        self.rng=random.Random(216)
        self.events=[]
        self.inputs={}
        self.internal=[None,None]
        self.generation=[0,0]
        self.sent=[False,False]
        self.forwarded=[0,0]
        self.dtls=[0,0]
        self.dropped=0
        self.nat=[self.bind('mapping',i) for i in range(2)]
        self.changed=[self.bind('dependent',i) for i in range(2)]
        self.discovery=[[self.bind('stun',i),self.bind('backup',i)] for i in range(2)]

    def bind(self,kind,i):
        sock=socket.socket(socket.AF_INET,socket.SOCK_DGRAM)
        sock.bind((self.ip,0))
        self.inputs[sock]=(kind,i)
        return sock

    def servers(self,role):
        return ','.join('stun:%s:%d'%s.getsockname() for s in self.discovery[int(role=='GUEST')])

    def discover(self,sock,i,src,data):
        if data[:2]!=b'\x00\x01' or data[4:8]!=struct.pack('!I',COOKIE) or len(data)<20:return
        if self.internal[i]!=src:
            if self.internal[i] is not None:
                # A new ICE socket must get a fresh outside port too.
                for pair,kind in [(self.nat,'mapping'),(self.changed,'dependent')]:
                    previous=pair[i]
                    pair[i]=self.bind(kind,i)
                    self.inputs.pop(previous)
                    previous.close()
            self.internal[i]=src
            self.generation[i]+=1
            self.sent[i]=False
        # A real STUN success reply; the public port is unique per simulated NAT.
        addr,port=self.nat[i].getsockname()
        value=struct.pack('!HHHHI',32,8,1,port^(COOKIE>>16),int.from_bytes(socket.inet_aton(addr),'big')^COOKIE)
        response=struct.pack('!HH',257,len(value)+8)+data[4:20]+value
        response+=struct.pack('!HHI',0x8028,4,zlib.crc32(response)^0x5354554e)
        sock.sendto(response,src)

    def route(self,kind,i,src,data):
        # Receiver i's public port is addressed by the other player j.
        j=1-i
        if self.internal[j]!=src or not self.internal[i]:return
        self.sent[j]=True
        if self.profile=='retry' and min(self.generation)<2:return
        symmetric=self.profile=='symmetric' or (self.profile=='mixed' and j==0)
        # Port-restricted inbound filtering. In mixed mode one side is open.
        if self.profile!='mixed' and not self.sent[i]:return
        if self.profile=='symmetric' and kind!='dependent':return
        if self.profile=='mixed' and i==0 and kind!='dependent':return
        if self.rng.random()*100<self.loss:
            self.dropped+=1
            return
        source=self.changed[j] if symmetric else self.nat[j]
        now=time.monotonic()
        delivery=now+max(0,self.delay+self.rng.uniform(-self.jitter,self.jitter))*.001
        heapq.heappush(self.events,(delivery,i,data,source,self.internal[i]))

    def tick(self):
        now=time.monotonic()
        while self.events and self.events[0][0]<=now:
            _,i,data,src,dest=heapq.heappop(self.events)
            if dest!=self.internal[i] or src not in self.inputs:continue
            src.sendto(data,dest)
            self.forwarded[i]+=1
            if data and data[0]==23:self.dtls[i]+=1
        timeout=min(.01,max(0,self.events[0][0]-now)) if self.events else .01
        for sock in select.select(list(self.inputs),[],[],timeout)[0]:
            if sock not in self.inputs:continue
            try:data,src=sock.recvfrom(65535)
            except ConnectionResetError:continue
            if src[0]!=self.ip:continue
            kind,i=self.inputs[sock]
            if kind in ('stun','backup'):
                if kind=='stun' and self.profile in ('backup','retry'):continue
                self.discover(sock,i,src,data)
            else:self.route(kind,i,src,data)

    def close(self):
        for s in self.inputs:s.close()
        print('UDP sockets per side',self.generation,'forwarded',self.forwarded,'DTLS application',self.dtls,'loss',self.dropped)


if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('profile',choices=['mapped','ipv6','dual','restricted','retry','symmetric','mixed','backup'])
    parser.add_argument('--delay',type=float,default=12)
    parser.add_argument('--jitter',type=float,default=3)
    parser.add_argument('--loss',type=float,default=1)
    opt=parser.parse_args()
    lab=None if opt.profile in ('ipv6','mapped','dual') else Wan(opt.profile,opt.delay,opt.jitter,opt.loss)
    try:
        success=exercise(opt.profile,lab)
        if lab:
            assert min(lab.generation)>0,'no STUN request from game'
            if opt.profile=='retry':assert min(lab.generation)>=2
            if opt.profile=='symmetric':assert max(lab.dtls)==0
            else:assert min(lab.dtls)>15,'did not use emulated WAN'
        raise SystemExit(0 if success else 1)
    finally:
        if lab:lab.close()
