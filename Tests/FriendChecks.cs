using System;
using System.Net;
using System.Threading;
using Featherline;

static class FriendChecks {
    static byte[] Read(CourtLink link){
        for(int i=0;i<3000;i++){
            byte[] packet=link.Receive();
            if(packet!=null)return packet;
            Thread.Sleep(1);
        }
        throw new Exception("Peer timeout");
    }
    public static void Latency(Action<bool,string> check){
        var old=new Singles();old.FriendMatch(1);
        var host=new Singles();host.FriendMatch(1);
        var guest=new Singles();guest.FriendMatch(1);
        guest.Mirror(host.Snapshot());
        var input=guest.Controls(1,0,false,false,false,null,0,4);
        host.AcceptControls(input);
        Array.Resize(ref input,input.Length-8);
        old.AcceptControls(input);
        check(!old.FastPeer && host.FastPeer && guest.FastPeer,"negotiate compact flights with compatible peers only");
        old.Input(Shot.Clear,0,4);host.Input(Shot.Clear,0,4);
        var legacy=old.Snapshot();var compact=host.Snapshot();
        Console.WriteLine("serve: legacy={0} compact={1}",legacy.Length-8,compact.Length);
        guest.Mirror(compact);
        check(compact.Length<600 && guest.Acknowledged==guest.InputSequence,"compact launch and input acknowledgement");
        bool exact=true;
        foreach(bool home in new[]{true,false}){
            foreach(var shot in new[]{Shot.Clear,Shot.Drop,Shot.Smash}){
                var path=Flight.Aim(shot,1.3,shot==Shot.Drop?1.6:5.5,1);
                host.StartFlight(home,path);guest.Mirror(host.Snapshot());
                var expected=host.Away.Path;var actual=guest.Home.Path;
                exact &= expected.Last.Time==actual.Last.Time && expected.Result==actual.Result;
                for(double t=0;t<expected.Last.Time;t+=.013)
                    exact &= (expected.At(t).P+actual.At(t).P*(-1)).Norm<.0001;
            }
        }
        check(exact,"both court orientations preserve timing, flight and verdict");
        host.StartFlight(true,Flight.Launch(new V3(.85,2.84,-2.28),new V3(0,-36,45)));
        guest.Mirror(host.Snapshot());
        check(guest.Home.Path.NetContact.HasValue && guest.Home.Path.Last.Time==host.Away.Path.Last.Time,"net impact retains full trajectory");
        using(var a=new CourtLink(IPAddress.Loopback,0))
        using(var b=new CourtLink(a.Invite)){
            for(int i=0;i<1500 && !(a.Ready && b.Ready);i++)Thread.Sleep(1);
            a.Probe();b.Probe();
            for(int i=0;i<1500 && (a.Rtt<0 || b.Rtt<0);i++)Thread.Sleep(1);
            check(a.Rtt>0 && b.Rtt>0 && a.Receive()==null && b.Receive()==null,"direct RTT handled outside match packets");
        }
    }
    public static void Run(Action<bool,string> check){
        Latency(check);
        var host=new Singles();host.FriendMatch(1);
        var guest=new Singles();guest.FriendMatch(1);
        using(var a=new CourtLink(IPAddress.Loopback,0)){
            using(var bad=new CourtLink(a.Invite.Substring(0,a.Invite.Length-32)+Guid.NewGuid().ToString("N"))){
                for(int i=0;i<1500 && !bad.Closed;i++)Thread.Sleep(1);
                check(bad.Closed && !a.Ready,"room refuses wrong invite");
            }
            using(var b=new CourtLink(a.Invite)){
                for(int i=0;i<1500 && !(a.Ready && b.Ready);i++)Thread.Sleep(1);
                check(a.Ready && b.Ready,"friend handshake");
                host.Away.Z=-5.9;host.Input(Shot.Clear,0,5);
                a.Send(host.Snapshot());guest.Mirror(Read(b));
                check(guest.Home.Landing.X==host.Away.Landing.X && guest.Home.Path.Last.P.Z==host.Away.Path.Last.P.Z &&
                      guest.Home.Phase==Stage.Incoming && !guest.LastA,"mirror landing and strike");
                while(!host.Away.Reached && host.State==RallyState.Play)host.Step(0,0,false);
                b.Send(guest.Controls(0,0,false,false,false,Shot.Drop,1.3,1.7));
                host.AcceptControls(Read(a));host.Step(0,0,false);
                check(!host.LastA && host.Rally==2,"friend returns shuttle");
                while(host.State==RallyState.Play)host.Step(0,0,false);
                a.Send(host.Snapshot());guest.Mirror(Read(b));
                check(guest.Score.A==1 && guest.Score.AServes && !host.Score.AServes,"mirror point and server");
                host.Continue();guest.Mirror(host.Snapshot());
                for(int i=0;i<180000 && !host.Score.Finished;i++){
                    if(host.State==RallyState.Serve)host.AcceptControls(guest.Controls(0,0,false,false,false,Shot.Clear,0,5));
                    var state=host.State;
                    host.Step(0,0,false);
                    if(host.State!=state || host.State==RallyState.Play && host.Timer<.01)guest.Mirror(host.Snapshot());
                }
                check(guest.Score.GamesA==2 && guest.Games.Count==2 && guest.TotalA==30 && guest.State==RallyState.Final,"mirror entire match and two games");
                var stale=guest.Controls(1,0,false,false,false,Shot.Clear,0,5);
                var next=new Singles();next.FriendMatch(2);guest.Mirror(next.Snapshot());
                next.AcceptControls(stale);
                check(next.RemoteX==0 && next.Rally==0,"stale friend input discarded on rematch");
                check(guest.Score.A==0 && guest.Games.Count==0 && guest.Round==2 && !guest.Score.AServes,"friend rematch resets history");
            }
            for(int i=0;i<1500 && !a.Closed;i++)Thread.Sleep(1);
            check(a.Closed,"peer exit detected");
        }
    }
}
