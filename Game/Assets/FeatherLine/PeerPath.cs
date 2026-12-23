using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Net;
using System.Net.Sockets;
using Unity.WebRTC;

namespace FeatherLine {
    // Main-thread ICE negotiation. The room carries control frames only during direct play.
    internal sealed class PeerPath : MatchLink {
        internal enum Op : byte { Hello=1, Description, Candidate, Up, Commit, Fallback, Alive, Retry }
        readonly Action<byte[]> relay;
        readonly Queue<byte[]> received=new Queue<byte[]>();
        readonly Queue<string> ice=new Queue<string>();
        readonly MemoryStream fragments=new MemoryStream();
        Op assembling;
        RTCPeerConnection pc;
        RTCDataChannel channel;
        RTCSetSessionDescriptionAsyncOperation operation;
        bool writing,remoteSet,disposed,reported,otherReady;
        string remote;
        const float ReceiveTimeout=4f;
        const int ReceiveQueueLimit=512;
        float lastData,nextKeepAlive,nextPeerProbe;
        public bool Active {get;private set;}
        public bool Failed {get;private set;}
        public bool HasPeer {get;private set;}
        readonly bool blockIce,mappedOnly;
        readonly bool trace,v6Only;
        readonly string[] stun;
        readonly HashSet<string> signalled=new HashSet<string>();
        readonly int[] echoes=new int[3];
        int echoCount,accepted,globalV6;
        bool awaiting;
        public bool CanRetry { get;private set; }
        public bool Checking=>HasPeer && !Ready && !Failed;
        public string Failure {get;private set;}
        void Log(string s){if(trace)UnityEngine.Debug.Log("PEER_ICE "+s);}
        void Fail(string why){if(!Failed)Failure=why;Failed=true;}
        public int Mappings {get;private set;}
        public PeerPath(bool host,Action<byte[]> send,bool test,bool block,bool mapped,bool onlyV6,string[] lab){
            Host=host;relay=send;blockIce=block;trace=test;mappedOnly=mapped;v6Only=onlyV6;
            stun=lab??new[]{"stun:stun.cloudflare.com:3478","stun:stun.l.google.com:19302"};
        }
        // A nine-byte unknown timing message is harmless to v0.6 clients.
        public static byte[] Frame(Op op){
            return new byte[]{3,70,76,80,(byte)op,0,0,0,2};
        }
        public static bool IsSignal(byte[] data){
            return data.Length>=6 && data[0]==3 && data[1]==70 && data[2]==76 && data[3]==80;
        }
        void Signal(Op op,string text){
            byte[] bytes=Encoding.UTF8.GetBytes(text);
            // Guest frames are limited to 64 bytes. Never fragment gameplay on this path.
            int part=Host?4096:58;
            for(int p=0;p<bytes.Length;p+=part){
                int n=Math.Min(bytes.Length-p,part);
                var frame=new byte[n+6];
                Buffer.BlockCopy(Frame(op),0,frame,0,5);
                frame[5]=(byte)(p+n==bytes.Length?1:0);
                Buffer.BlockCopy(bytes,p,frame,6,n);
                relay(frame);
            }
        }
        void StartIce(){
            var config=new RTCConfiguration{
                iceServers=Array.ConvertAll(stun,url=>new RTCIceServer{urls=new[]{url}})
            };
            pc=new RTCPeerConnection(ref config);
            pc.OnIceCandidate=c=>{
                if(disposed || Active || c==null)return;
                string line=c.Candidate;
                var fields=line.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
                if(fields.Length<8 || !string.Equals(fields[2],"udp",StringComparison.OrdinalIgnoreCase))return;
                bool mapped=fields[7]=="srflx";
                IPAddress ip;
                if(!IPAddress.TryParse(fields[4],out ip)){
                    Log("non-literal candidate "+fields[7]);
                    return;
                }
                if(IPAddress.IsLoopback(ip) || ip.IsIPv6LinkLocal){Log("local-only "+fields[7]);return;}
                bool v6=ip.AddressFamily==AddressFamily.InterNetworkV6;
                bool global=v6 && (ip.GetAddressBytes()[0]&224)==32;
                if(!signalled.Add(fields[4]+"/"+fields[5]))return;
                if(mapped)Mappings++;
                if(global)globalV6++;
                Log("local "+fields[7]+" family="+(v6?6:4)+" globalV6="+global);
                if(blockIce || (mappedOnly && !mapped) || (v6Only && !global) || line.Length>512)return;
                // Separate quotas keep virtual adapters from crowding out public addresses.
                if(global?sentV6++<4:mapped?sentMappings++<4:sentCandidates++<4)
                    Signal(Op.Candidate,line);
            };
            pc.OnIceConnectionChange=s=>Log("state="+s);
            pc.OnIceGatheringStateChange=s=>Log("gather="+s+" mappings="+Mappings+" ipv6="+globalV6);
            pc.OnConnectionStateChange=s=>{
                if(s==RTCPeerConnectionState.Failed || s==RTCPeerConnectionState.Closed)Fail("connection-"+s);
            };
            channel=pc.CreateDataChannel("court",new RTCDataChannelInit{negotiated=true,id=0,ordered=true});
            channel.OnClose=()=>Fail("channel-closed");
            channel.OnMessage=msg=>{
                if(disposed)return;
                if(msg.Length<1 || msg.Length>(Host?64:60000) || received.Count>=ReceiveQueueLimit){Fail("receive-limit");return;}
                lastData=UnityEngine.Time.realtimeSinceStartup;
                bool pong=msg.Length==9 && msg[0]==2;
                if(!Timing(msg))received.Enqueue(msg);
                else if(pong && awaiting && Rtt>0 && echoCount<echoes.Length){
                    echoes[echoCount++]=Rtt;awaiting=false;
                }
            };
            if(Host)Local();
        }
        int sentCandidates,sentMappings,sentV6;
        void Local(){writing=true;operation=pc.SetLocalDescription();}
        public void Accept(byte[] msg){
            var op=(Op)msg[4];
            if(op==Op.Fallback){Fail("remote-fallback");return;}
            if(op==Op.Hello){
                if(!HasPeer){HasPeer=true;CanRetry=msg.Length==9 && msg[8]>=2;StartIce();}
                return;
            }
            if(!HasPeer || Active || Failed)return;
            if(op==Op.Up){otherReady=true;return;}
            if(op==Op.Commit){
                if(!Host && reported)Activate();
                return;
            }
            if(op!=Op.Description && op!=Op.Candidate)return;
            if((fragments.Length>0 && assembling!=op) || fragments.Length+msg.Length-6>8192)throw new InvalidDataException();
            assembling=op;
            fragments.Write(msg,6,msg.Length-6);
            if(msg[5]==0)return;
            string text=Encoding.UTF8.GetString(fragments.ToArray());
            fragments.SetLength(0);
            if(op==Op.Description){
                if(remoteSet || remote!=null || !text.Contains("m=application ") || text.Contains("a=candidate:") ||
                    text.Contains("m=audio ") || text.Contains("m=video "))throw new InvalidDataException();
                remote=text;
            }else if(!blockIce && ice.Count<12 && text.Length<=512 && text.StartsWith("candidate:") &&
                     text.IndexOf(" udp ",StringComparison.OrdinalIgnoreCase)>=0)ice.Enqueue(text);
        }
        void Activate(){
            Active=true;
            lastData=UnityEngine.Time.realtimeSinceStartup;
            nextKeepAlive=lastData+5;nextPeerProbe=lastData+.5f;
        }
        public void Advance(float now,int relayMs){
            if(!HasPeer || Failed)return;
            if(Active){
                // Brief stalls on either Unity main thread can delay data callbacks
                // while ICE and the reliable data channel remain connected.
                if(now-lastData>=ReceiveTimeout){
                    WebRTC.ExecutePendingTasks(2);
                    now=UnityEngine.Time.realtimeSinceStartup;
                    if(Failed)return;
                    if(now-lastData>=ReceiveTimeout){
                        if(trace)UnityEngine.Debug.Log($"PEER_STALL silence={now-lastData:F3}s buffered={channel.BufferedAmount} ice={pc.IceConnectionState}");
                        Fail("receive-timeout");return;
                    }
                }
                if(channel.BufferedAmount>65536){Fail("send-backpressure");return;}
                if(now>=nextPeerProbe){
                    Probe();nextPeerProbe=now+.5f;
                    if(Failed)return;
                }
                if(now>=nextKeepAlive){relay(Frame(Op.Alive));nextKeepAlive=now+5;}
                return;
            }
            if(operation!=null){
                if(!operation.IsDone)return;
                if(operation.IsError){Fail("description-"+operation.Error.errorType);return;}
                operation=null;
                if(writing){
                    var lines=new StringBuilder();
                    foreach(var line in pc.LocalDescription.sdp.Split('\n')){
                        if(line.StartsWith("a=candidate:") || line.StartsWith("a=end-of-candidates") || line.Length==0)continue;
                        lines.Append(line.TrimEnd('\r')).Append("\r\n");
                    }
                    Signal(Op.Description,lines.ToString());
                }else{
                    remoteSet=true;
                    if(!Host)Local();
                }
            }
            if(remote!=null && !remoteSet && operation==null){
                var desc=new RTCSessionDescription{type=Host?RTCSdpType.Answer:RTCSdpType.Offer,sdp=remote};
                remote=null;writing=false;operation=pc.SetRemoteDescription(ref desc);
            }
            if(remoteSet){
                while(ice.Count>0){
                    using(var c=new RTCIceCandidate(new RTCIceCandidateInit{candidate=ice.Dequeue(),sdpMid="0",sdpMLineIndex=0}))
                    {
                        bool added=pc.AddIceCandidate(c);
                        if(added)accepted++;
                        Log("remote "+c.Type+" accepted="+added+" total="+accepted);
                    }
                }
            }
            if(channel.ReadyState!=RTCDataChannelState.Open)return;
            Ready=true;
            if(echoCount<echoes.Length){
                if(!awaiting){awaiting=true;Probe();}
                return;
            }
            if(!reported){
                Array.Sort(echoes);
                int median=echoes[1];
                if(trace)UnityEngine.Debug.Log("P2P_ECHO ms="+median+" relayMs="+relayMs+" srflx="+Mappings);
                if(median>50 && relayMs>0 && median>relayMs+10){Fail("slower-than-relay");return;}
                reported=true;relay(Frame(Op.Up));
            }
            if(Host && otherReady){relay(Frame(Op.Commit));Activate();}
        }
        public override void Send(byte[] data){
            try{if(!disposed && channel.ReadyState==RTCDataChannelState.Open)channel.Send(data);else Fail("send-not-open");}
            catch(Exception ex){Fail("send-"+ex.GetType().Name);}
        }
        public override byte[] Receive(){return received.Count>0?received.Dequeue():null;}
        public override void Dispose(){
            if(disposed)return;
            disposed=true;Closed=true;
            if(channel!=null)channel.Dispose();
            if(pc!=null)pc.Dispose();
            fragments.Dispose();
        }
    }
}
