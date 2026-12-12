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
        Check(smash.Result==Verdict.In && Math.Abs(smash.Last.P.Z-4)<.002,"smash reaches target");
        Check(clear.Peak>drop.Peak && clear.Last.Time>drop.Last.Time && drop.Last.Time>smash.Last.Time,"flight profiles differ");
        Check(smash.At(.08).V.Norm<smash.Path[0].V.Norm,"drag slows smash");
        Check(Flight.Aim(Shot.Clear,0,6.4,1.3).Result==Verdict.Out,"overhit clear");
        Flight net=Flight.Aim(Shot.Smash,0,.5,1);
        Check(net.Result==Verdict.Net && Math.Abs(net.Last.P.Z)<1e-7,"high speed net crossing");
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
        Console.WriteLine("{0} passed, {1} failed",count-failed,failed);
        return failed==0?0:1;
    }
}
