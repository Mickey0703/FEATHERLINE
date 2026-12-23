"""FeatherLine UDP mapping check. Only STUN and this machine's own two sockets."""
import ipaddress, os, select, socket, struct, time

COOKIE = 0x2112a442
def request():
    return struct.pack('!HHI', 1, 0, COOKIE) + os.urandom(12)

def binding(s, server):
    req = request()
    for wait in (.6, 1.2, 1.8):
        s.sendto(req, server)
        until = time.monotonic()+wait
        while select.select([s], [], [], max(0, until-time.monotonic()))[0]:
            try:
                data, addr = s.recvfrom(2048)
            except ConnectionResetError:
                break
            if addr != server or data[:2]!=b'\x01\x01' or data[4:20]!=req[4:20]:
                continue
            i = 20
            while i+4 <= len(data):
                kind,n = struct.unpack_from('!HH',data,i)
                if kind == 32 and n==8 and data[i+5]==1:
                    port,ip=struct.unpack_from('!HI',data,i+6)
                    return str(ipaddress.IPv4Address(ip ^ COOKIE)), port ^ (COOKIE>>16)
                i += 4 + ((n+3)&~3)

def exchange(pair, target):
    tokens = [request(), request()]
    count=[0,0]
    for _ in range(5):
        for i,s in enumerate(pair):
            s.sendto(tokens[i], target[1-i])
        deadline = time.monotonic()+.25
        while True:
            ready=select.select(pair,[],[],max(0,deadline-time.monotonic()))[0]
            if not ready: break
            for s in ready:
                try: msg=s.recv(2048)
                except ConnectionResetError: continue
                i=pair.index(s)
                if msg==tokens[1-i]:count[i]+=1
    return count

def main():
    cf=(socket.gethostbyname('stun.cloudflare.com'),3478)
    with socket.socket(socket.AF_INET,socket.SOCK_DGRAM) as route:
        route.connect(cf)
        local=route.getsockname()[0]
    with socket.socket(socket.AF_INET,socket.SOCK_DGRAM) as a, socket.socket(socket.AF_INET,socket.SOCK_DGRAM) as b:
        pair=(a,b)
        for s in pair:s.bind((local,0))
        print('local UDP received /5:',exchange(pair,[s.getsockname() for s in pair]))
        first=[binding(s,cf) for s in pair]
        if not all(first):raise RuntimeError('missing STUN reply')
        print('Cloudflare: mapped both, same IPv4:',first[0][0]==first[1][0], 'distinct ports:',first[0][1]!=first[1][1])
        print('mapped UDP received /5:',exchange(pair,first))
        try:
            g=(socket.gethostbyname('stun.l.google.com'),19302)
            alt=[binding(s,g) for s in pair]
            print('Second STUN: same IP / same port:',[(p[0]==q[0],p[1]==q[1]) if q else None for p,q in zip(first,alt)])
        except OSError:print('secondary STUN unavailable')
        print('Cloudflare: original mapping retained:',[binding(s,cf)==m for s,m in zip(pair,first)])
if __name__=='__main__':main()
