using System.Collections;
using System.IO;
using System.Net;
using UnityEngine;

namespace Featherline {
    public sealed partial class CourtView {
        bool probeRoom,probeHost;
        IEnumerator RoomProbe(){
            yield return null;
            ShowRoom();adapter=addresses.Count-1;
            if(probeHost)Capture("Room");
            string file=Path.Combine(Application.dataPath,"../probe.invite");
            var args=System.Environment.GetCommandLineArgs();
            bool cloud=System.Array.IndexOf(args,"--public-relay")>=0;
            bool local=System.Array.IndexOf(args,"--local-relay")>=0;
            if(cloud || local){
                string code=probeHost?null:File.ReadAllText(file);
                bool direct=System.Array.IndexOf(args,"--try-direct")>=0;
                var relay=new RoomRelay(code,direct?IPAddress.Loopback:null,cloud?RoomRelay.Endpoint:"ws://127.0.0.1:8787/v1/",true);
                link=relay;
                if(probeHost){
                    while(!relay.Registered && !relay.Closed)yield return null;
                    if(relay.Closed){Debug.LogError("ROOM_REGISTRATION "+relay.Failure);Application.Quit(8);yield break;}
                    Capture("Code");File.WriteAllText(file,relay.Invite);
                }
            }else if(probeHost){
                link=new CourtLink(IPAddress.Loopback,0);
                File.WriteAllText(file,link.Invite);
            }else link=new CourtLink(File.ReadAllText(file));
            float deadline=NowUI+85;
            bool point=false,final=false,logged=false,ended=false,latencyShown=false;
            while(NowUI<deadline && link!=null){
                if(!latencyShown && duel.Friends && duel.State==RallyState.Play && Transport.Rtt>0 && duel.Points>0){
                    latencyShown=true;Capture(probeHost?"HostRTT":"GuestRTT");
                }
                if(duel.Friends && duel.Points==1 && !logged){
                    logged=true;
                    point=duel.Longest>=2;
                    Debug.Log("FRIEND_RALLY "+duel.Longest);
                    Debug.Log("FRIEND_POINT "+duel.Score.A+"-"+duel.Score.B+" serveHome="+duel.Score.AServes);
                }
                if(duel.State==RallyState.Final && !ended){
                    ended=true;
                    final=duel.Points==30 && (probeHost?duel.Score.GamesB:duel.Score.GamesA)==2 && duel.Longest>=2;
                    Debug.Log("FRIEND_FINAL "+duel.TotalA+"-"+duel.TotalB);
                }
                if(duel.Round==2 && final && point && latencyShown && duel.Points==0){
                    Debug.Log("FRIEND_OK relay="+ViaRelay+" rematch="+duel.Round+" host="+probeHost);
                    if(probeHost)yield return new WaitForSecondsRealtime(1.5f);
                    Application.Quit(0);yield break;
                }
                yield return null;
            }
            Debug.LogError("FRIEND_FAILED "+roomNote+" round="+duel.Round+" points="+duel.Points);
            Application.Quit(7);
        }
    }
}
