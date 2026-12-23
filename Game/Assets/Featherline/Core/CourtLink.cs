using System;
using System.Collections.Generic;
using System.IO;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace Featherline {
    public abstract class MatchLink : IDisposable {
        public bool Host {get;protected set;}
        public string Invite {get;protected set;}
        public volatile bool Ready,Closed;
        // Peer echo on the transport thread, independent of game time, frame rate and clock sync.
        long outstanding,answered;
        int lastRtt;
        public int Rtt {
            get {
                long when=Interlocked.Read(ref answered);
                return when==0 || Stopwatch.GetTimestamp()-when>3*Stopwatch.Frequency?-1:Volatile.Read(ref lastRtt);
            }
        }
        public void Probe(){
            long now=Stopwatch.GetTimestamp();
            long previous=Interlocked.Read(ref outstanding);
            if(previous!=0 && now-previous<2*Stopwatch.Frequency)return;
            Interlocked.Exchange(ref outstanding,now);
            byte[] ping=new byte[9];ping[0]=1;
            Buffer.BlockCopy(BitConverter.GetBytes(now),0,ping,1,8);
            Send(ping);
        }
        protected bool Timing(byte[] msg){
            if(msg.Length!=9 || msg[0]==4)return false; // player card, not a timing frame
            if(msg[0]==1){msg[0]=2;Send(msg);}
            else if(msg[0]==2){
                long start=BitConverter.ToInt64(msg,1);
                if(start>0 && Interlocked.CompareExchange(ref outstanding,0,start)==start){
                    long now=Stopwatch.GetTimestamp();
                    Volatile.Write(ref lastRtt,(int)Math.Max(1,Math.Round((now-start)*1000.0/Stopwatch.Frequency)));
                    Interlocked.Exchange(ref answered,now);
                }
            }
            return true;
        }
        public abstract void Send(byte[] msg);
        public abstract byte[] Receive();
        public abstract void Dispose();
    }
    // One trusted peer per invitation. Socket work stays off the render thread.
    public sealed class CourtLink : MatchLink {
        public const int Port=45860;
        readonly TcpListener listener;
        TcpClient peer;
        readonly Queue<byte[]> inbox=new Queue<byte[]>(),outbox=new Queue<byte[]>();
        readonly object gate=new object();
        public CourtLink(IPAddress address,int port){
            Host=true;
            listener=new TcpListener(address,port);
            listener.Start(1);
            Invite="FL6/"+address+"/"+((IPEndPoint)listener.LocalEndpoint).Port+"/"+Guid.NewGuid().ToString("N");
            Start(Connect);
        }
        public CourtLink(string invitation){
            Invite=invitation.Trim();
            var parts=Invite.Split('/');
            IPAddress ip;int port;Guid key;
            if(parts.Length!=4 || parts[0]!="FL6" || !IPAddress.TryParse(parts[1],out ip) ||
                ip.AddressFamily!=AddressFamily.InterNetwork || !int.TryParse(parts[2],out port) ||
                port<1024 || port>65535 || !Guid.TryParseExact(parts[3],"N",out key))
                throw new FormatException();
            Start(Connect);
        }
        void Start(ThreadStart work){
            new Thread(delegate(){
                try{work();}
                catch(Exception){Dispose();}
            }){IsBackground=true}.Start();
        }
        void Connect(){
            var parts=Invite.Split('/');
            var key=Guid.ParseExact(parts[3],"N").ToByteArray();
            if(Host){
                while(!Closed){
                    var candidate=listener.AcceptTcpClient();
                    candidate.ReceiveTimeout=3000;
                    try{
                        var token=new BinaryReader(candidate.GetStream()).ReadBytes(16);
                        if(token.Length==16 && new Guid(token)==new Guid(key)){
                            peer=candidate;listener.Stop();break;
                        }
                    }catch(IOException){}
                    candidate.Close();
                }
            }else{
                peer=new TcpClient();
                var result=peer.BeginConnect(IPAddress.Parse(parts[1]),int.Parse(parts[2]),null,null);
                if(!result.AsyncWaitHandle.WaitOne(8000))throw new IOException();
                peer.EndConnect(result);
                peer.GetStream().Write(key,0,key.Length);
            }
            if(Closed){if(peer!=null)peer.Close();return;}
            peer.NoDelay=true;peer.ReceiveTimeout=10000;peer.SendTimeout=4000;
            var stream=peer.GetStream();
            if(Host)stream.WriteByte(6);
            else if(stream.ReadByte()!=6)throw new IOException();
            var reader=new BinaryReader(stream);
            var writer=new BinaryWriter(stream);
            Ready=true;
            Start(delegate(){
                while(!Closed){
                    byte[] msg;
                    lock(gate){
                        while(outbox.Count==0 && !Closed)Monitor.Wait(gate);
                        if(Closed)return;
                        msg=outbox.Dequeue();
                    }
                    writer.Write((ushort)msg.Length);writer.Write(msg);
                }
            });
            while(!Closed){
                int size=reader.ReadUInt16();
                if(size<1 || size>(Host?64:60000))throw new IOException();
                var msg=reader.ReadBytes(size);
                if(msg.Length!=size)throw new IOException();
                if(Timing(msg))continue;
                lock(gate){
                    if(inbox.Count>=180)throw new IOException();
                    inbox.Enqueue(msg);
                }
            }
        }
        public override void Send(byte[] msg){
            lock(gate){
                if(outbox.Count>=120){Dispose();return;}
                if(Closed)return;
                outbox.Enqueue(msg);Monitor.Pulse(gate);
            }
        }
        public override byte[] Receive(){lock(gate)return inbox.Count==0?null:inbox.Dequeue();}
        public override void Dispose(){
            lock(gate){
                if(Closed)return;
                Closed=true;Ready=false;Monitor.PulseAll(gate);
                if(listener!=null)listener.Stop();
                if(peer!=null)peer.Close();
            }
        }
    }
}
