#if UNITY_STANDALONE_OSX && !UNITY_EDITOR_WIN
using System;
using System.IO;
using System.Net.WebSockets;
using System.Threading;

namespace FeatherLine {
    // RoomRelay already owns a receive thread and a single writer.
    internal sealed class MacSocket : IDisposable {
        readonly ClientWebSocket socket=new ClientWebSocket();
        public void Connect(Uri uri){
            socket.Options.Proxy=null;
            using(var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(15)))
                socket.ConnectAsync(uri,timeout.Token).GetAwaiter().GetResult();
        }
        public void Send(byte[] data,bool text=false){
            socket.SendAsync(new ArraySegment<byte>(data),text?WebSocketMessageType.Text:WebSocketMessageType.Binary,
                true,CancellationToken.None).GetAwaiter().GetResult();
        }
        public int Receive(byte[] data,out bool text){
            int used=0;
            while(true){
                if(used==data.Length)throw new InvalidDataException();
                var result=socket.ReceiveAsync(new ArraySegment<byte>(data,used,data.Length-used),
                    CancellationToken.None).GetAwaiter().GetResult();
                if(result.MessageType==WebSocketMessageType.Close)throw new EndOfStreamException("Room closed");
                used+=result.Count;
                if(result.EndOfMessage){text=result.MessageType==WebSocketMessageType.Text;return used;}
            }
        }
        public void Dispose(){socket.Dispose();}
    }
}
#endif
