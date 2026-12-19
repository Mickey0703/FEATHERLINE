using System;
using Featherline;
static class SinglesChecks
{
    static void Tick(Singles game,bool attack)
    {
        if(game.State==RallyState.Serve && game.Score.AServes)game.Input(Shot.Clear,0,5);
        var p=game.Home;
        double dx=0,dz=0;
        if(attack && p.Phase==Stage.Incoming){
            dx=p.Landing.X-p.X;dz=p.Landing.Z-p.Z;
            bool drop=game.Rally%4<2;
            if(p.Reached)game.Input(drop?Shot.Drop:Shot.Smash,game.Away.X>0?2.38:-2.38,drop?1.4:5.8);
        }
        double gain=Math.Max(.6,Math.Sqrt(dx*dx+dz*dz));
        game.Step(dx/gain,dz/gain,true);
    }
    public static void Run(Action<bool,string> check){
        var blocked=new Singles();
        blocked.Home.Leap();
        for(int k=0;k<24;k++)blocked.Home.Move(0,0,false);
        var blockedPath=Flight.Launch(new V3(.85,2.84,-2.28),new V3(0,-36,45));
        blocked.StartFlight(true,blockedPath);
        while(blocked.State==RallyState.Play && blocked.Timer<2)blocked.Step(0,0,false);
        check(blocked.Score.B==1 && blocked.Home.Height>.03 && blocked.Reason==Finish.Net,"ground contact scores once while athlete is airborne");
        blocked.Continue();
        check(blocked.State==RallyState.Point,"skip cannot cut off landing");
        for(int k=0;k<80;k++)blocked.Step(0,0,false);
        check(blocked.Home.Height==0 && blocked.Home.Swing>.5 && blocked.Points==1,"finish descent and swing after scoring");
        foreach(bool right in new[]{true,false})foreach(bool deep in new[]{true,false}){
            Flight f=Flight.Serve(right,deep);
            Console.WriteLine("serve x={0:F2} z={1:F2} net={2:F2}",f.Last.P.X,f.Last.P.Z,f.Clearance);
            check(Singles.Legal(f,true,right)&& !Singles.Legal(f,true,!right) &&
                f.Path[0].P.Y<1.15 && f.Clearance>0,"diagonal "+(right?"right":"left")+(deep?" long":" short"));
        }
        check(!Singles.Legal(Flight.Aim(Shot.Drop,-1,1.7,1),true,true),"short of service line");
        var deuce=new Singles(true,81);
        bool fourteen=false,twenty=false;
        for(int i=0;i<180000 && deuce.Games.Count==0;i++){
            if(deuce.Score.A==14 && deuce.Score.B==14)
                fourteen=!deuce.NextWins(true)&&!deuce.NextWins(false);
            if(deuce.Score.A==20 && deuce.Score.B==20)
                twenty=deuce.NextWins(true)&&deuce.NextWins(false);
            Tick(deuce,deuce.Score.A<=deuce.Score.B);
        }
        check(fourteen,"14-all requires two clear");
        check(twenty,"both players have game point at 20-all");
        check(deuce.Score.A==21 && deuce.Score.B==20 && deuce.Points==41 &&
            deuce.State==RallyState.BetweenGames,"live deuce game ends 21-20");
        check(deuce.Remaining==30,"game break starts with 30 seconds");
        for(int i=0;i<1200;i++)deuce.Step(0,0,false);
        check(deuce.Remaining==21,"break clock includes settling time");
        deuce.SkipBreak();
        check(deuce.Remaining==1 && deuce.State==RallyState.BetweenGames,"skip preserves board exit transition");
        deuce.Continue();
        check(deuce.Score.Swapped && deuce.Score.AServes && deuce.Score.ServeRight &&
            deuce.Score.A==0 && deuce.Score.B==0 && deuce.Number==2,"winner serves on new end");
        var game=new Singles();
        game.Input(Shot.Clear,0,5);
        for(int i=0;i<1500 && game.Points==0;i++)Tick(game,false);
        check(game.TotalB==1 && !game.Score.AServes && !game.Score.ServeRight,"rally and change of service");
        check(game.Rally==2 && game.State==RallyState.Point,"AI returns legal opening serve");
        game.Continue();
        check(game.Home.X<0 && game.Away.X<0 && game.State==RallyState.Serve,"left diagonal positions after reception");
        for(int i=0;i<210;i++)Tick(game,false);
        check(game.LastA==false && game.Home.Phase==Stage.Incoming,"computer starts next point");
        bool interval=false,change=false,decider=false;
        int intervalTicks=0,betweenTicks=0;
        game=new Singles();
        for(int i=0;i<180000 && !game.Score.Finished;i++){
            if(game.State==RallyState.Interval){
                intervalTicks++;interval=true;if(game.DeciderBreak)decider=game.Score.Swapped;
            }
            if(game.State==RallyState.BetweenGames){betweenTicks++;change=true;}
            Tick(game,game.Games.Count!=1);
        }
        Console.WriteLine("games {0} points={1}:{2} longest={3}",string.Join(", ",game.Games.ToArray()),game.TotalA,game.TotalB,game.Longest);
        check(Math.Abs(intervalTicks/360.0-15-Singles.BreakIntro)<.01 && Math.Abs(betweenTicks/240.0-30-Singles.BreakIntro)<.01,"full countdowns expire and resume automatically");
        check(interval && change,"automatic intervals and game changes");
        check(game.State==RallyState.Final && game.Games.Count==3 && decider,"three live games with deciding end change");
        check(game.PreviousGames==2 && game.Number==3 && game.Games[2].A==game.Score.A && game.Games[2].B==game.Score.B,"final third game appears only once");
        check(game.Games[0].A==15 && game.Games[1].B==15,"history retains both players across end changes");
        int total=game.Points;
        game.Continue();game.Input(Shot.Clear,0,5);
        for(int i=0;i<600;i++)Tick(game,true);
        check(game.State==RallyState.Final && total==game.Points,"full time locks events");
        check(game.Longest>=3 && game.TotalA>=game.WinnersA && game.TotalB>=game.WinnersB,"rally and scoring consistency");
        var elite=new Singles(true,47){Difficulty=4,Adaptive=true};
        int errors=0;
        for(int i=0;i<240000 && !elite.Score.Finished;i++){
            int points=elite.Points;
            Tick(elite,true);
            if(elite.Points>points && !elite.LastA && elite.WonA)errors++;
        }
        Console.WriteLine("ELITE games={0} points={1}:{2} faults={3} longest={4} energy={5:F1}",string.Join(", ",elite.Games.ToArray()),elite.TotalA,elite.TotalB,errors,elite.Longest,elite.Away.Energy);
        check(elite.Score.GamesB==2 && elite.Level==4 && errors==0,"elite defeats attacking script without unforced errors");
        var straight=new Singles(false,77);
        for(int i=0;i<60000&&!straight.Score.Finished;i++)Tick(straight,false);
        check(straight.PreviousGames==1 && straight.Number==2,"straight games show only two columns");
        check(straight.Games.Count==2 && straight.Score.GamesB==2 && straight.TotalB==30,"straight games finish without third game");
    }
}
