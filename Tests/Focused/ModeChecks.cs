using System;
using FeatherLine;
static class ModeChecks {
    static void Check(bool ok,string test){if(!ok)throw new Exception(test);}
    static void Main(){
        var p=new Practice{Contact=new V3(1,1.2,-3),Stroke=Shot.Drop,AimX=2.59,AimZ=1.2,VX=5};
        Check(!p.Professional && p.ReturnFlight().Result==Verdict.In,"standard line");
        p.Professional=true;
        var one=p.ReturnFlight();var two=p.ReturnFlight();
        Check(one.Result==Verdict.Out && one.Last.P.X==two.Last.P.X && one.Last.P.Z==two.Last.P.Z,"repeatable");
        foreach(bool mode in new[]{true,false})foreach(bool stats in new[]{true,false}){
            var host=new Singles{SyncChances=stats};host.Home.Professional=mode;host.FriendMatch(1);
            var guest=new Singles();guest.Home.Professional=!mode;guest.FriendMatch(1);
            guest.Mirror(host.Snapshot());
            Check(host.Away.Professional==mode && guest.Home.Professional==mode && guest.Away.Professional==mode && guest.FastPeer,"mode sync");
        }
        foreach(var drill in new[]{Drill.Short,Drill.Sideline,Drill.Deep}){
            var s=new Singles();s.FriendMatch(1);s.Rally=1;
            var path=Flight.Guided(Flight.Origin,Shot.Drop,drill==Drill.Deep?0:2.593,drill==Drill.Short?1.2:drill==Drill.Deep?6.703:4.5);
            s.StartFlight(true,path);
            while(s.State==RallyState.Play)s.Step(0,0,false);
            Check(s.Film.Current.drill==drill && s.Film.Explanation.Contains("3 毫米"),s.Film.Explanation);
        }
        int[] kills=new int[7],drops=new int[7],punch=new int[7],fake=new int[7];
        for(int style=0;style<7;style++){
            for(int i=0;i<120;i++){
                var s=new Singles(true,i+12){Difficulty=2,AwayStyle=style,ErrorTier=4,Rally=2};
                s.Away.X=0;s.Away.Z=-3.65;s.Home.Z=i%2==0?-4.5:-3.6;
                s.StartFlight(true,Flight.Aim(Shot.Clear,(i%3-1)*.85,4.15+(i%4)*.45,1));
                while(s.State==RallyState.Play && s.LastA)s.Step(0,0,false);
                if(s.LastA)continue;
                var a=s.Away;
                Check(a.Path.Result==Verdict.In,"elite control");
                if(a.Stroke==Shot.Smash)kills[style]++;
                if(a.Stroke==Shot.Drop)drops[style]++;
                if(a.PunchClear)punch[style]++;
                if(a.Deceived)fake[style]++;
            }
            Console.WriteLine("style {0} attack {1} drop {2} punch {3} disguise {4}",style,kills[style],drops[style],punch[style],fake[style]);
        }
        Check(kills[1]>kills[0] && kills[2]<kills[0] && kills[3]<kills[0] && drops[4]>drops[0] && punch[5]>punch[0] && fake[6]>fake[2] && fake[6]>fake[0] && kills[6]>0 && drops[5]>0,"styles");
        Check(kills[1]>=kills[0]+20 && drops[4]>drops[2]+20 && punch[5]>punch[2]+10 &&
            fake[6]>fake[0]+30 && kills[2]>0 && kills[4]>0,"distinct styles without eliminating variation");
        Console.WriteLine("MODE_PASS");
    }
}
