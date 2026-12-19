using System;
using Featherline;

class Checks
{
    static int count,failed;
    static void Check(bool ok,string name)
    {
        count++; if(!ok) failed++;
        Console.WriteLine("{0} {1}",ok?"PASS":"FAIL",name);
    }
    static void Win(Match m,bool a){ for(int i=0;i<15;i++)m.Point(a); }
    static int Main()
    {
        Flight clear=Flight.Aim(Shot.Clear,0,5.7,1), drop=Flight.Aim(Shot.Drop,0,1.6,1), smash=Flight.Aim(Shot.Smash,0,4,1);
        foreach(Flight f in new[]{clear,drop,smash})
            Console.WriteLine("z={0:F3}m peak={1:F2}m net={2:F2}m speed={3:F1}m/s time={4:F3}s",f.Last.P.Z,f.Peak,f.Clearance,f.Path[0].V.Norm,f.Last.Time);
        Check(clear.Result==Verdict.In && Math.Abs(clear.Last.P.Z-5.7)<.002,"high clear reaches backcourt");
        Check(drop.Result==Verdict.In && Math.Abs(drop.Last.P.Z-1.6)<.002,"drop lands in forecourt");
        Check(smash.Result==Verdict.In && smash.TapeTouch && smash.Last.P.Z<4 &&
            smash.Opposite().TapeTouch,"brushing the tape slows but clears the net");
        var clean=Flight.Aim(Shot.Smash,0,4.9,1);
        Check(!clean.TapeTouch && clean.Result==Verdict.In && Math.Abs(clean.Last.P.Z-4.9)<.002,"clean smash reaches target");
        var low=new V3(0,1.4,-1.6);
        Check(Flight.Select(Shot.Clear,low)==Technique.Lift && Flight.Select(Shot.Smash,low)==Technique.Drive &&
            Flight.Select(Shot.Drop,low)==Technique.Net,"low contacts select lift, drive and net shot");
        Check(Flight.AimFrom(low,Shot.Clear,0,5.7,1).Result==Verdict.In &&
            Flight.AimFrom(low,Shot.Smash,0,5.7,1).Result==Verdict.In &&
            Flight.AimFrom(low,Shot.Drop,0,1.3,1).Result==Verdict.In,"low returns clear the net");
        Check(clear.Peak>drop.Peak && clear.Last.Time>drop.Last.Time && drop.Last.Time>smash.Last.Time,"flight profiles differ");
        Check(smash.At(.08).V.Norm<smash.Path[0].V.Norm,"drag slows smash");
        Check(Flight.Aim(Shot.Clear,0,6.4,1.3).Result==Verdict.Out,"overhit clear");
        Flight net=Flight.Aim(Shot.Smash,0,.5,1);
        Check(net.Result==Verdict.Net && net.NetContact.HasValue && Math.Abs(net.NetContact.Value.P.Z)<1e-7,"high speed net crossing");
        var impact=net.NetContact.Value;
        Check(net.Last.P.Z<0 && net.Last.P.Y==0 && net.Last.Time>impact.Time+.1,"blocked smash drops to floor on striker side");
        Check(net.At(impact.Time+.04).V.Z<0 && net.At(impact.Time+.05).P.Y<impact.P.Y &&
             net.At(impact.Time+.08).V.Y<net.At(impact.Time+.04).V.Y,"rebound decelerates and gravity continues");
        Check(smash.NetContact.HasValue && smash.Last.P.Y==0 && smash.Last.P.Z>0 &&
            smash.Last.Time>smash.NetContact.Value.Time,"tape brush keeps flying to contact with floor");
        var mirror=net.Opposite();
        Check(mirror.Last.P.Z>0 && mirror.At(impact.Time+.02).V.Z>0,"rebound mirrored for far side");
        Check(Flight.Inside(new V3(-2.59,0,6.7)) && !Flight.Inside(new V3(2.5901,0,4)) && !Flight.Inside(new V3(0,0,6.7001)),"single lines in, beyond out");
        Check(Math.Abs(Flight.Tape(0)-1.524)<1e-8 && Math.Abs(Flight.Tape(-3.05)-1.55)<1e-8,"net centre and posts");
        Check(Flight.Launch(new V3(0,.01,-.01),new V3(0,-40,2)).Result==Verdict.Out,"floor before net");
        Flight left=Flight.Aim(Shot.Clear,-2,6,1),right=Flight.Aim(Shot.Clear,2,6,1);
        Check(Math.Abs(left.Last.P.X+right.Last.P.X)<.0001 && Math.Abs(left.Last.P.X+2)<.002,"left-right symmetry");
        Check(left.At(100).Time==left.Last.Time && left.At(-1).Time==0,"playback endpoints");
        bool grid=true;
        foreach(Shot sh in Enum.GetValues(typeof(Shot)))
        for(int i=-3;i<=3;i++)for(int j=1;j<=8;j++)foreach(double p in new[]{.7,1,1.3}){
            Flight f=Flight.Aim(sh,i,j,p);
            grid &= f.Last.Time>0 && f.Last.Time<10 && f.Last.P.Y>=0 && (f.Result==Verdict.Net || f.Last.P.Y==0);
        }
        Check(grid,"504 combinations terminate without tunnelling below floor");
        Match m=new Match(true);
        m.Point(false);
        Check(!m.AServes && !m.ServeRight,"service changes and odd serves left");
        for(int i=1;i<14;i++)m.Point(false);
        for(int i=0;i<15;i++)m.Point(true);
        Check(!m.GameOver,"15-14 is live");
        m.Point(true);
        Check(m.GameOver && m.GamesA==1,"16-14 is final");
        m.NextGame();
        Check(m.AServes && m.Swapped && m.ServeRight && m.B==0,"winner serves after ends switch");
        Win(m,false);m.NextGame();
        for(int i=0;i<8;i++)m.Point(false);
        Check(m.Swapped && m.Interval,"decider switch at 8");
        for(int i=0;i<8;i++)m.Point(true);
        Check(m.Swapped && !m.Interval,"no second switch at 8-8");
        for(int i=8;i<20;i++){m.Point(true);m.Point(false);}
        Check(!m.GameOver,"20-20 is live");m.Point(false);
        Check(m.Finished && m.GamesB==2 && m.B==21,"21-20 ends match");
        bool locked=false;try{m.Point(true);}catch(InvalidOperationException){locked=true;}
        Check(locked,"completed score locked");
        var drill=new Practice();
        for(int j=0;j<6000 && drill.In<6;j++){
            if(drill.Reached){
                Shot kind=(Shot)(drill.Hits%3);
                drill.Request(kind,.5,kind==Shot.Drop?1.85:6);
            }
            drill.Step(0,0,false);
            if(drill.Swing==0)Console.WriteLine("{0} y={1:F2} z={2:F2} clearance={3:F2}",drill.Stroke,drill.Contact.Y,drill.Contact.Z,drill.Path.Clearance);
        }
        Check(drill.In==6 && drill.Streak==6 && drill.Attempts==6,"six consecutive fixed feeds, all three strokes");
        Check(drill.Returned && (drill.Contact+drill.Path.Path[0].P*(-1)).Norm<.00001,"return starts at actual contact");
        var mover=new Practice();
        for(int j=0;j<500;j++)mover.Step(1,-1,true);
        Check(mover.X<=3.45 && mover.Z>=-7.28 && mover.Hits==0 && mover.Attempts>=1,"player confined to own end, miss recovers");
        mover.Leap();for(int j=0;j<34;j++)mover.Step(0,0,false);
        Check(mover.Height>.45,"jump reaches apex");
        mover.Leap();for(int j=0;j<45;j++)mover.Step(0,0,false);
        Check(mover.Height==0,"no midair jump");
        var practice=new Practice{Mode=Drill.Corners};
        bool bounds=true;
        for(int j=0;j<120*50 && practice.Hits<8;j++){
            var p=practice;
            if(p.Phase==Stage.Ready){p.Step(0,0,false);continue;}
            double dx=p.Landing.X-p.X,dz=p.Landing.Z-p.Z;
            if(p.Phase==Stage.Incoming)bounds &= p.Landing.Z<0 && p.Path.Peak>2.4;
            if(p.Reached)p.Request(Shot.Clear,0,5.3);
            p.Step(Math.Abs(dx)>.22?Math.Sign(dx):0,Math.Abs(dz)>.22?Math.Sign(dz):0,true);
        }
        Check(bounds && practice.Hits==8 && practice.Attempts==8,"cover all four corners twice");
        var early=new Practice();
        while(early.Phase==Stage.Ready)early.Step(0,0,false);
        early.Request(Shot.Clear,0,6);
        while(early.Phase==Stage.Incoming)early.Step(0,0,false);
        Check(!early.Returned && early.Hits==0,"early input expires before contact");
        SinglesChecks.Run(Check);
        PlacementChecks.Run(Check);
        TacticsChecks.Run(Check);
        FriendChecks.Run(Check);
        Console.WriteLine("{0} passed, {1} failed",count-failed,failed);
        return failed==0?0:1;
    }
}
