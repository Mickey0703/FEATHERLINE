using System;
using System.IO;
using System.Collections.Concurrent;
using System.Net;

using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace FeatherLine {
    public sealed class RoomRelay : MatchLink {
        public const string Endpoint="wss://featherline-play.pages.dev/v1/";
        public volatile bool Registered,Direct;
        public bool P2P=>peer!=null && peer.Active;
        public MatchLink Transport=>Direct?(MatchLink)candidate:P2P?(MatchLink)peer:this;
        public bool Negotiating=>paired && !Ready;
        public bool Resync {get;private set;}
        readonly ConcurrentQueue<byte[]> negotiation=new ConcurrentQueue<byte[]>();
        volatile bool paired;
        PeerPath peer;
        float started;
        bool attempted,retried,awaitingRetry;
        internal bool OnlyV6;
        internal string[] LabStun;
        internal bool BlockIce,InterruptTest,MappedOnly;
        public volatile string Failure="";
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR_WIN
        readonly MacSocket socket=new MacSocket();
#else
        readonly WindowsSocket socket=new WindowsSocket();
#endif
        readonly CancellationTokenSource stop=new CancellationTokenSource();
        readonly ConcurrentQueue<byte[]> inbox=new ConcurrentQueue<byte[]>(),pending=new ConcurrentQueue<byte[]>();
        readonly SemaphoreSlim signal=new SemaphoreSlim(0);
        readonly IPAddress local;
        readonly bool test;
        CourtLink candidate;
        public RoomRelay(string code,IPAddress address,string endpoint=Endpoint,bool testMode=false){
            Host=code==null;local=address;test=testMode;
            if(Host){
                var bytes=new byte[4];
                using(var rng=RandomNumberGenerator.Create())rng.GetBytes(bytes);
                code=(BitConverter.ToUInt32(bytes,0)%1000000).ToString("D6");
            }
            Invite=code;
            Task.Run(()=>Run(new Uri(endpoint+(Host?"host/":"join/")+code)));
        }
        bool Nearby(IPAddress ip){
            if(local==null)return false;
            if(test && IPAddress.IsLoopback(ip) && IPAddress.IsLoopback(local))return true;
            var a=local.GetAddressBytes();var b=ip.GetAddressBytes();
            return b.Length==4 && (a[0]==10 || a[0]==192 && a[1]==168 || a[0]==172 && a[1]>=16 && a[1]<=31)
                && a[0]==b[0] && a[1]==b[1] && a[2]==b[2] && !ip.Equals(local);
        }
        void Control(string text){socket.Send(Encoding.ASCII.GetBytes(text),true);}
        void Run(Uri uri){
            try{
                socket.Connect(uri);
                if(test)UnityEngine.Debug.Log("ROOM_CONNECTED host="+uri.Host+" proxy=none");
                if(Closed){socket.Dispose();return;}
                var buffer=new byte[Host?128:60000];
                while(!Closed){
                    bool text;
                    int used=socket.Receive(buffer,out text);
                    if(!text){
                        if(!paired || used<1 || inbox.Count>=150 || (Host && used>64))throw new InvalidDataException();
                        byte[] data=new byte[used];Buffer.BlockCopy(buffer,0,data,0,used);
                        if(PeerPath.IsSignal(data)){
                            if(negotiation.Count>=128)throw new InvalidDataException();
                            negotiation.Enqueue(data);
                        }else if(!Timing(data))inbox.Enqueue(data);
                        continue;
                    }
                    if(paired || Ready)throw new InvalidDataException();
                    string msg=Encoding.ASCII.GetString(buffer,0,used);
                    if(msg=="WAIT" && Host){Registered=true;continue;}
                    if(msg=="OFFER" && Host){
                        if(local!=null && (test || !IPAddress.IsLoopback(local))){
                            try{candidate=new CourtLink(local,CourtLink.Port);}catch(System.Net.Sockets.SocketException){}
                        }
                        Control(candidate==null?"RELAY":candidate.Invite);
                    }else if(msg.StartsWith("FL6/") && !Host){
                        string[] p=msg.Split('/');
                        IPAddress ip;
                        if(p.Length==4 && p[2]=="45860" && IPAddress.TryParse(p[1],out ip) && Nearby(ip)){
                            candidate=new CourtLink(msg);
                            for(int i=0;i<65 && !candidate.Ready && !candidate.Closed;i++)Thread.Sleep(20);
                        }
                        Control(candidate!=null && candidate.Ready?"DIRECT":"RELAY");
                    }else if(msg=="DIRECT"){
                        if(candidate==null || !candidate.Ready)throw new IOException();
                        Direct=true;Ready=true;
                        socket.Dispose();
                        return;
                    }else if(msg=="RELAY"){
                        if(candidate!=null)candidate.Dispose();
                        candidate=null;paired=true;
                        Task.Run(Pump);
                    }else throw new InvalidDataException();
                }
            }catch(Exception ex){
                Failure=ex.GetType().Name;
                if(test)UnityEngine.Debug.Log("ROOM_CAUSE "+ex.GetBaseException().Message);
                Dispose();socket.Dispose();
            }
        }
        void Pump(){
            try{
                while(!Closed){
                    signal.Wait(stop.Token);
                    byte[] data;
                    if(pending.TryDequeue(out data))
                        socket.Send(data);
                }
            }catch(Exception){Dispose();}
        }
        void BeginIce(float now){
            if(peer!=null)peer.Dispose();
            started=now;
            peer=new PeerPath(Host,QueueRelay,test,BlockIce,MappedOnly,OnlyV6,LabStun);
            QueueRelay(PeerPath.Frame(PeerPath.Op.Hello));
        }
        // A single fresh ICE agent gets a new UDP socket and mappings. The ordered
        // acknowledgement separates in-flight SDP from the previous generation.
        void Retry(float now){
            retried=true;awaitingRetry=Host;
            if(test)UnityEngine.Debug.Log("P2P_RETRY fresh ICE");
            QueueRelay(PeerPath.Frame(PeerPath.Op.Retry));
            BeginIce(now);
        }
        // Only the Unity thread owns the WebRTC connection. WinHTTP stays alive for recovery.
        public void TickPeer(){
            if(!paired || Closed)return;
            float now=UnityEngine.Time.realtimeSinceStartup;
            try{
                if(!attempted){
                    attempted=true;BeginIce(now);
                }
                byte[] msg;
                while(negotiation.TryDequeue(out msg)){
                    if(peer==null)continue;
                    if(msg[4]==(byte)PeerPath.Op.Retry){
                        if(!Host && !retried && peer.CanRetry && !P2P)Retry(now);
                        else if(Host && awaitingRetry)awaitingRetry=false;
                        continue;
                    }
                    if(awaitingRetry)continue;
                    if(msg[4]==(byte)PeerPath.Op.Hello && !peer.HasPeer)Probe();
                    peer.Accept(msg);
                }
                if(peer==null)return;
                peer.Advance(now,Rtt);
                float elapsed=now-started;
                if(Host && !retried && peer.CanRetry && peer.Checking && elapsed>4.5f && inbox.IsEmpty){
                    Retry(now);return;
                }
                float deadline=peer.HasPeer?(retried?5.5f:6.5f):2.35f;
                if(peer.Failed || (!P2P && (elapsed>deadline || !inbox.IsEmpty)) || (P2P && InterruptTest)){
                    UseRelay();
                }else if(P2P)Ready=true;
            }catch(Exception ex){
                if(test)UnityEngine.Debug.LogWarning("P2P negotiation "+ex.Message);
                UseRelay();
            }
        }
        void UseRelay(){
            var old=peer;
            if(old!=null && old.HasPeer)QueueRelay(PeerPath.Frame(PeerPath.Op.Fallback));
            Resync=P2P;
            peer=null;Ready=true;
            if(test)UnityEngine.Debug.Log("P2P_RELAY recovery="+Resync+" srflx="+(old==null?0:old.Mappings)+" cause="+(old?.Failure??(InterruptTest?"test":"timeout-or-legacy")));
            if(old!=null)old.Dispose();
        }
        public void Synced(){Resync=false;}
        public void ReleasePeer(){
            var old=peer;peer=null;
            if(old!=null)old.Dispose();
        }
        public override void Send(byte[] msg){
            if(Closed)return;
            if(Direct){candidate.Send(msg);return;}
            if(P2P && (msg.Length!=9 || msg[0]==4)){peer.Send(msg);return;}
            QueueRelay(msg);
        }
        void QueueRelay(byte[] msg){
            if(pending.Count>=90){Dispose();return;}
            pending.Enqueue(msg);signal.Release();
        }
        public override byte[] Receive(){
            if(Direct){
                if(candidate.Closed){Dispose();return null;}
                return candidate.Receive();
            }
            if(P2P)return peer.Receive();
            byte[] data;return inbox.TryDequeue(out data)?data:null;
        }
        public override void Dispose(){
            if(Closed)return;
            Closed=true;Ready=false;stop.Cancel();
            if(candidate!=null)candidate.Dispose();
            if(!Direct)Task.Run(()=>socket.Dispose());
        }
    }
}
