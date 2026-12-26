using System.Collections;
using System.IO;
using System.Net;
using UnityEngine;

namespace FeatherLine {
    public sealed partial class CourtView {
        bool probeRoom,probeHost;
        void RoomCapture(string name){
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--no-room-capture")>=0)return;
            var watch=System.Diagnostics.Stopwatch.StartNew();Capture(name);
            Debug.Log($"PEER_CAPTURE name={name} ms={watch.Elapsed.TotalMilliseconds:F0}");
        }
        IEnumerator RoomProbe(){
            yield return null;
            autoReplay=true;quiet=false;professional=probeHost; // Guest preference deliberately conflicts with the host.
            activeCard=probeHost?new PlayerCard{tag="QIN",hand=1,build=2,kit=1,bat=1,line=2,tension=4,style=1}:
                new PlayerCard{tag="CHEN",kit=2,bat=2,line=1,tension=1,style=2};
            pref=probeHost?"fl09.host.probe.":"fl09.guest.probe.";
            activeSlot=0;
            BeginName(26);ReadName(probeHost?"FeatherABC":"Z");ConfirmName();
            PlayerPrefs.SetInt(LookKey(27),probeHost?4:3);
            DressForPlay();
            ShowRoom();adapter=addresses.Count-1;
            if(probeHost)RoomCapture("Room");
            string file=Path.Combine(Application.dataPath,"../probe.invite");
            var args=System.Environment.GetCommandLineArgs();
            bool cloud=System.Array.IndexOf(args,"--public-relay")>=0;
            bool local=System.Array.IndexOf(args,"--local-relay")>=0;
            if(cloud || local){
                string code=probeHost?null:File.ReadAllText(file);
                bool direct=System.Array.IndexOf(args,"--try-direct")>=0;
                var relay=new RoomRelay(code,direct?IPAddress.Loopback:null,cloud?RoomRelay.Endpoint:"ws://127.0.0.1:8787/v1/",true);
                relay.MappedOnly=System.Array.IndexOf(args,"--mapped-only")>=0;
                relay.OnlyV6=System.Array.IndexOf(args,"--v6-only")>=0;
                string lab=System.Environment.GetEnvironmentVariable(probeHost?"FL_LAB_HOST":"FL_LAB_GUEST");
                if(relay.MappedOnly && !string.IsNullOrEmpty(lab))relay.LabStun=lab.Split(',');
                relay.BlockIce=System.Array.IndexOf(args,"--block-ice")>=0;
                link=relay;
                if(probeHost){
                    while(!relay.Registered && !relay.Closed)yield return null;
                    if(relay.Closed){Debug.LogError("ROOM_REGISTRATION "+relay.Failure);Application.Quit(8);yield break;}
                    RoomCapture("Code");File.WriteAllText(file,relay.Invite);
                }
            }else if(probeHost){
                link=new CourtLink(IPAddress.Loopback,0);
                File.WriteAllText(file,link.Invite);
            }else link=new CourtLink(File.ReadAllText(file));
            float deadline=NowUI+85;
            bool replayed=false;
            bool cards=false;
            bool point=false,final=false,logged=false,ended=false,latencyShown=false;
            while(NowUI<deadline && link!=null){
                if(!cards && duel.Friends && remoteCard!=null && duel.Rally>0){
                    var p=remoteCard;
                    cards=duel.Home.Professional && duel.Away.Professional && opponent==friendFigure && opponent.Remote && p.tag==(probeHost?"Z":"FEATHERABC") && PlayerTag==(probeHost?"FEATHERABC":"Z") &&
                        p.hand==(probeHost?0:1) && p.build==(probeHost?0:2) && p.kit==(probeHost?2:3) && Look.kit==(probeHost?3:2) && human.Wears(Look) && opponent.Wears(p) &&
                        p.bat==(probeHost?2:1) && p.line==(probeHost?1:2) && p.tension==(probeHost?1:4) &&
                        duel.Home.PowerFactor==1 && duel.Home.MovementFactor==1 && duel.Home.CostFactor==1 &&
                        duel.Away.PowerFactor==1 && duel.Away.MovementFactor==1 && duel.Away.CostFactor==1;
                    Debug.Log("FRIEND_CARD "+cards+" "+PlayerTag+" vs "+FriendTag+" colors="+Look.kit+"/"+p.kit+" width="+ScoreNameWidth(FriendTag));
                    if(!cards){Application.Quit(10);yield break;}
                }
                if(!replayed && duel.Show==Segment.Replay && duel.ShowTime>Lead+.12f){
                    replayed=duel.Film.Total==2 && duel.Film.Current.highlight && duel.Film.Current.peak>0;
                    if(!replayed){Debug.LogError("REPLAY_SYNC_FAILED");Application.Quit(12);yield break;}
                    Debug.Log("REPLAY_SYNC_OK "+duel.Film.Current.peak+" km/h");
                }
                if(!latencyShown && duel.Friends && duel.State==RallyState.Play && Transport.Rtt>0 && duel.Points>0){
                    latencyShown=true;RoomCapture(probeHost?"HostRTT":"GuestRTT");
                    if(!probeHost && (System.Array.IndexOf(args,"--peer-hitch")>=0 || System.Array.IndexOf(args,"--peer-hitch-long")>=0)){
                        int delay=System.Array.IndexOf(args,"--peer-hitch-long")>=0?5000:1600;
                        Debug.Log("PEER_HITCH "+delay+"ms");System.Threading.Thread.Sleep(delay);
                    }
                    if(probeHost && link is RoomRelay connected && connected.P2P && System.Array.IndexOf(args,"--drop-peer")>=0)
                        connected.InterruptTest=true;
                }
                if(duel.Friends && duel.Points==1 && !logged){
                    logged=true;
                    point=duel.Longest>=2;

                    Debug.Log("FRIEND_RALLY "+duel.Longest);
                    if(!point){Application.Quit(9);yield break;}
                    Debug.Log("FRIEND_POINT "+duel.Score.A+"-"+duel.Score.B+" serveHome="+duel.Score.AServes);
                }
                if(duel.State==RallyState.Final && !ended){
                    ended=true;
                    final=replayed && duel.AllStats.Rallies==30 && duel.Score.Conversion(!probeHost,true)=="2 / 2" && duel.Points==30 && (probeHost?duel.Score.GamesB:duel.Score.GamesA)==2 && duel.Longest>=2;
                    Debug.Log("FRIEND_FINAL "+duel.TotalA+"-"+duel.TotalB);
                }
                if(duel.Round==2 && duel.Home.Professional && duel.Away.Professional && cards && gotKit && remoteCard!=null && human.Wears(Look) && opponent.Wears(remoteCard) && opponent==friendFigure && final && point && latencyShown && duel.Points==0){
                    cardTime=NowUI;RoomCapture(probeHost?"HostKit":"GuestKit");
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
