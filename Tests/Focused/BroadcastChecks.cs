using System;
using FeatherLine;
class BroadcastChecks {
    static void Check(bool ok,string what){if(!ok)throw new Exception(what);}
    static void Main(){
        foreach(bool sync in new[]{false,true}){
            var host=new Singles{SyncChances=sync};host.FriendMatch(1);
            var peer=new Singles();peer.FriendMatch(1);
            host.Show=Segment.Entrance;host.ShowTime=1.5f;peer.Mirror(host.Snapshot());
            Check(peer.Show==Segment.Entrance && peer.ShowTime==1.5f,"entrance");
            host.Show=Segment.Live;
            for(int game=0;game<2;game++){
                for(int point=0;point<15;point++){
                    host.Home.Stroke=Shot.Smash;host.Home.Contact=new V3(.3,2.63,-3);
                    host.Home.AttackRun=2;host.Away.X=2.3;
                    host.Rally=4;
                    var f=Flight.Guided(host.Home.Contact,Shot.Smash,2.3,4.2);
                    host.StartFlight(true,f);peer.Mirror(host.Snapshot());
                    Check(Singles.SmashSpeed(host.Home,f,false)==(int)Math.Round(f.Path[0].V.Norm*3.6),"radar");
                    Check(Singles.SmashSpeed(host.Home,f,true)==0,"serve");
                    while(host.State==RallyState.Play){
                        host.Step(1,0,false);
                        if(host.State==RallyState.Play)peer.Mirror(host.Snapshot());
                    }
                    host.BeginHighlight();host.ShowTime=2;
                    peer.Mirror(host.Snapshot());peer.Mirror(host.Snapshot());
                    Check(host.ReplaySpan>0 && host.ReplaySpan<3.52 && peer.ReplaySpan==host.ReplaySpan,"short replay timing");
                    Check(peer.Film.Total==host.Points && peer.Film.Current.highlight && peer.Show==Segment.Replay,"highlight");
                    Check(peer.Film.Current.peak==host.Film.Current.peak && !peer.Film.Current.won,"remote point");
                    if(host.BreakSeconds>0 || host.State==RallyState.Final){
                        var a=host.AllStats.A;var b=peer.AllStats.B;
                        Check(a.Peak==b.Peak && b.Smashes==host.Points && b.Middle==host.Points && b.Metres>0 && b.Average==a.Average,"mirrored stats");
                        Check(peer.GameStats.Rallies==point+1 && peer.GameStats.Longest==5,"game totals");
                    }
                    host.Show=Segment.Live;
                    if(host.State!=RallyState.Final){host.Continue();peer.Mirror(host.Snapshot());}
                }
            }
            host.Show=Segment.Award;peer.Mirror(host.Snapshot());
            Check(peer.Show==Segment.Award && peer.AllStats.Rallies==30 && peer.Film.Highlight(-1,1)==0,"award");
            var next=new Singles();next.FriendMatch(2);peer.Mirror(next.Snapshot());
            Check(peer.Film.Total==0 && peer.AllStats.Rallies==0,"rematch");
        }
        foreach(bool net in new[]{true,false}){
            var s=new Singles{Rally=12};s.FriendMatch(1);
            s.Home.Contact=new V3(.5,1.4,-3);s.Home.Stroke=Shot.Smash;
            var f=net?Flight.Launch(s.Home.Contact,new V3(0,-2,18)):Flight.Guided(s.Home.Contact,Shot.Drop,2.85,1.3);
            s.StartFlight(true,f);
            while(s.State==RallyState.Play)s.Step(0,0,false);
            Check(!s.Film.Current.highlight && s.AllStats.A.Unforced==1 && s.AllStats.A.Smashes==0,"exclude errors and drives");
        }
        Console.WriteLine("BROADCAST_CORE_PASS");
    }
}
