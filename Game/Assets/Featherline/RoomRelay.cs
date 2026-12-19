using System;
using System.IO;
using System.Collections.Concurrent;
using System.Net;

using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Featherline {
    public sealed class RoomRelay : MatchLink {
        public const string Endpoint="wss://featherline-play.pages.dev/v1/";
        public volatile bool Registered,Direct;
        public MatchLink Transport=>Direct?candidate:this;
        public volatile string Failure="";
        readonly WindowsSocket socket=new WindowsSocket();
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
                        if(!Ready || used<1 || inbox.Count>=150 || (Host && used>64))throw new InvalidDataException();
                        byte[] data=new byte[used];Buffer.BlockCopy(buffer,0,data,0,used);
                        if(!Timing(data))inbox.Enqueue(data);
                        continue;
                    }
                    if(Ready)throw new InvalidDataException();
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
                        candidate=null;Ready=true;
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
        public override void Send(byte[] msg){
            if(Closed)return;
            if(Direct){candidate.Send(msg);return;}
            if(pending.Count>=90){Dispose();return;}
            pending.Enqueue(msg);signal.Release();
        }
        public override byte[] Receive(){
            if(Direct){
                if(candidate.Closed){Dispose();return null;}
                return candidate.Receive();
            }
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
