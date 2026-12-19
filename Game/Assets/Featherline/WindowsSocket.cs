using System;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading;
using System.ComponentModel;

namespace Featherline {
    // Windows player: use the OS proxy and certificate store. Synchronous calls only on worker threads.
    internal sealed class WindowsSocket : IDisposable {
        const string Lib="winhttp.dll";
        [DllImport(Lib,CharSet=CharSet.Unicode,SetLastError=true,ExactSpelling=true)]
        static extern IntPtr WinHttpOpen(string agent,uint mode,string proxy,string bypass,uint flags);
        [DllImport(Lib,CharSet=CharSet.Unicode,SetLastError=true,ExactSpelling=true)]
        static extern IntPtr WinHttpConnect(IntPtr session,string host,ushort port,uint reserved);
        [DllImport(Lib,CharSet=CharSet.Unicode,SetLastError=true,ExactSpelling=true)]
        static extern IntPtr WinHttpOpenRequest(IntPtr connection,string method,string path,string version,string referer,IntPtr types,uint flags);
        [DllImport(Lib,SetLastError=true)] static extern bool WinHttpSetOption(IntPtr h,uint option,IntPtr value,uint length);
        [DllImport(Lib,SetLastError=true)] static extern bool WinHttpSetTimeouts(IntPtr h,int resolve,int connect,int send,int receive);
        [DllImport(Lib,SetLastError=true)] static extern bool WinHttpSendRequest(IntPtr h,IntPtr headers,int n,IntPtr data,int length,int total,IntPtr context);
        [DllImport(Lib,SetLastError=true)] static extern bool WinHttpReceiveResponse(IntPtr h,IntPtr reserved);
        [DllImport(Lib,SetLastError=true)] static extern bool WinHttpQueryHeaders(IntPtr h,uint query,IntPtr name,out uint value,ref uint len,IntPtr index);
        [DllImport(Lib,SetLastError=true)] static extern IntPtr WinHttpWebSocketCompleteUpgrade(IntPtr h,IntPtr context);
        [DllImport(Lib)] static extern uint WinHttpWebSocketReceive(IntPtr h,[Out] byte[] data,int size,out int count,out int kind);
        [DllImport(Lib)] static extern uint WinHttpWebSocketQueryCloseStatus(IntPtr h,out ushort code,[Out] byte[] reason,int size,out int length);
        [DllImport(Lib)] static extern uint WinHttpWebSocketSend(IntPtr h,int kind,byte[] data,int length);
        [DllImport(Lib)] static extern bool WinHttpCloseHandle(IntPtr h);
        IntPtr session,connection,socket;
        readonly byte[] fragment=new byte[16384];
        static readonly IntPtr zero=IntPtr.Zero;
        static void Check(bool ok){if(!ok)throw new Win32Exception(Marshal.GetLastWin32Error());}
        static IntPtr Handle(IntPtr h){Check(h!=zero);return h;}
        public void Connect(Uri uri){
            bool secure=uri.Scheme=="wss";
            var site=new UriBuilder(uri){Scheme=secure?"https":"http"}.Uri;
            var proxy=WebRequest.GetSystemWebProxy().GetProxy(site);
            string address=secure && proxy!=null && proxy!=site && proxy.Scheme=="http"?proxy.Authority:null;
            session=Handle(WinHttpOpen("FEATHERLINE/0.6",secure?(address==null?4u:3u):1u,address,null,0));
            Check(WinHttpSetTimeouts(session,6000,7000,6000,12000));
            connection=Handle(WinHttpConnect(session,uri.Host,(ushort)uri.Port,0));
            var req=Handle(WinHttpOpenRequest(connection,"GET",uri.PathAndQuery,null,null,zero,secure?0x800000u:0));
            try{
                Check(WinHttpSetOption(req,114,zero,0));
                Check(WinHttpSendRequest(req,zero,0,zero,0,0,zero));
                Check(WinHttpReceiveResponse(req,zero));
                uint size=4,status;
                Check(WinHttpQueryHeaders(req,0x20000013,zero,out status,ref size,zero));
                if(status!=101)throw new IOException("Handshake "+status);
                socket=Handle(WinHttpWebSocketCompleteUpgrade(req,zero));
            }finally{WinHttpCloseHandle(req);}
        }
        public void Send(byte[] msg,bool text=false){
            uint error=WinHttpWebSocketSend(socket,text?2:0,msg,msg.Length);
            if(error!=0)throw new Win32Exception((int)error);
        }
        public int Receive(byte[] data,out bool text){
            int used=0;
            while(true){
                int count,kind;
                uint error=WinHttpWebSocketReceive(socket,fragment,fragment.Length,out count,out kind);
                if(error!=0)throw new Win32Exception((int)error);
                if(kind==4){
                    ushort code;int length;
                    WinHttpWebSocketQueryCloseStatus(socket,out code,fragment,fragment.Length,out length);
                    throw new EndOfStreamException("Room closed "+code+" "+System.Text.Encoding.UTF8.GetString(fragment,0,Math.Min(length,80)));
                }
                if(count>data.Length-used)throw new InvalidDataException();
                Buffer.BlockCopy(fragment,0,data,used,count);used+=count;
                if(kind==0 || kind==2){text=kind==2;return used;}
            }
        }
        static void Close(ref IntPtr handle){
            var h=Interlocked.Exchange(ref handle,IntPtr.Zero);
            if(h!=IntPtr.Zero)WinHttpCloseHandle(h);
        }
        public void Dispose(){Close(ref socket);Close(ref connection);Close(ref session);}
    }
}
