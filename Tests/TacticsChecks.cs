using System;
using FeatherLine;
static class TacticsChecks
{
    static Singles Feed(int seed=5){
        var m=new Singles(true,seed);
        m.Home.X=m.Away.X=0;m.Home.Z=-4.35;m.Away.Z=-3.65;
        m.Rally=1;m.StartFlight(false,Flight.Aim(Shot.Clear,0,4.78,1));
        return m;
    }
    static void Advance(Singles m,double remaining){
        while(m.State==RallyState.Play && !m.LastA && m.Home.Path.Last.Time-m.Timer>remaining)m.Step(0,0,false);
    }
    public static void Run(Action<bool,string> check){
        int previous=-1;
        for(int level=0;level<=4;level++){
            int smashes=0,drops=0,clears=0,legal=0;
            for(int i=0;i<120;i++){
                var game=new Singles(true,100+i){Difficulty=level};
                game.Away.X=0;game.Away.Z=-3.65;game.Rally=2;
                game.StartFlight(true,Flight.Aim(Shot.Clear,(i%3-1)*.85,4.15+(i%4)*.45,1));
                while(game.State==RallyState.Play && game.LastA)game.Step(0,0,false);
                if(game.LastA)continue;
                var p=game.Away;
                if(p.Stroke==Shot.Smash && p.Contact.Y>=2.12){
                    smashes++;
                    if(p.Path.Result==Verdict.In)legal++;
                }else if(p.Stroke==Shot.Drop)drops++;
                else if(p.Stroke==Shot.Clear)clears++;
            }
            Console.WriteLine("level {0}: smash={1} legal={2} drop={3} clear={4}",level,smashes,legal,drops,clears);
            check(smashes>previous && legal>=smashes*(level==4?1:.9) && drops>0 && clears>0,"controlled attacks increase with level "+level);
            previous=smashes;
        }
        check(previous>=60,"world class punishes at least half of attackable high balls");
        var a=Feed();var b=Feed();var c=Feed();
        foreach(var m in new[]{a,b,c})Advance(m,.86);
        a.Input(Shot.Smash,1.8,5);b.Input(Shot.Smash,-1.9,6);c.Input(Shot.Drop,1.8,1.8);
        foreach(var m in new[]{a,b,c})Advance(m,.52);
        check(a.Away.X==b.Away.X && a.Away.Z==b.Away.Z,"identical visible windup hides both target axes");
        check(a.Away.Z<c.Away.Z && a.Home.Visible==Shot.Smash,"visible preparation changes anticipation");
        a.Input(Shot.Drop,1.8,1.8);
        foreach(var m in new[]{a,b,c})Advance(m,0);
        check(a.LastA && a.Home.Deceived && a.Home.Style==Variant.Slice,"late switch creates disguised slice");
        check(b.Home.Style==Variant.Power && b.Home.Path.Path[0].V.Norm>37,"early preparation powers smash");
        for(int i=0;i<60 && a.LastA && a.State==RallyState.Play;i++)a.Step(0,0,false);
        Console.WriteLine("FEINT wrongSteps={0} Z={1:F2} VZ={2:F2}",a.Brain.WrongSteps,a.Away.Z,a.Away.VZ);
        check(a.Brain.WrongSteps>0,"deceptive shot forces computer to brake");
        var learner=new Opponent();
        for(int i=0;i<6;i++)learner.Observe(new V3(1.9,0,-5),Shot.Clear);
        check(learner.SideBias>.7 && learner.ReadDepth(null,4)<-4,"repeated deep corner learned");
        for(int i=0;i<5;i++)learner.Observe(new V3(-1.9,0,-1),Shot.Drop);
        check(learner.SideBias<0 && learner.ReadDepth(null,4)>-3.65,"recent pattern overrides older reads");
        var fatigue=new Practice();
        for(int i=0;i<900;i++)fatigue.Move(i%120<60?1:-1,0,true);
        check(Math.Abs(fatigue.Energy-52)<.01 && fatigue.Explosive==1,"sprint lasts 7.5 seconds before slowdown");
        for(int i=0;i<360;i++)fatigue.Move(i%120<60?1:-1,0,true);
        double energy=fatigue.Energy,cap=fatigue.Reserve;
        check(energy<40 && cap<100 && fatigue.Explosive<1,"repeated sprints reduce both reserves and acceleration");
        for(int i=0;i<2000;i++)fatigue.Move(0,0,false);
        check(fatigue.Energy==cap && fatigue.Reserve==cap,"rest restores to current ceiling only");
        fatigue.Rest(42,8);
        check(fatigue.Reserve>cap && fatigue.Reserve<=100,"game interval restores long term capacity");
        var snap=Feed();Advance(snap,.48);snap.Input(Shot.Smash,0,6);Advance(snap,0);
        check(snap.Home.Style==Variant.Snap && snap.Home.Path.Path[0].V.Norm<37,"quick snap smash");
        var jumping=Feed();Advance(jumping,.76);jumping.Home.Leap();jumping.Input(Shot.Smash,0,6);Advance(jumping,0);
        check(jumping.Home.Style==Variant.Jump && jumping.Home.Path.Path[0].V.Norm>50,"jump smash has higher speed");
        var cross=new Practice{Phase=Stage.Incoming,X=-1.4,Z=-1.77};
        cross.Path=Flight.Launch(new V3(-1.38,1.43,-1.3),new V3(.01,-1,-2));
        cross.Request(Shot.Drop,1.86,1.78);
        check(cross.TryContact() && cross.Style==Variant.Cross && cross.ReturnFlight().Result==Verdict.In,"cross court net finish");
        var tired=new Practice{Energy=17,Stroke=Shot.Smash,Style=Variant.Power,Contact=new V3(.4,2.55,-4.1),AimX=-1.62,AimZ=6};
        var slow=tired.ReturnFlight();tired.Energy=100;
        var fresh=tired.ReturnFlight();
        check(slow.Path[0].V.Norm<fresh.Path[0].V.Norm && (slow.Last.P+fresh.Last.P*(-1)).Norm<.05,"fatigue affects pace while preserving locked aim");
        var miss=Feed();
        while(miss.State==RallyState.Play)miss.Step(0,0,false);
        check(miss.Film.Explanation.Contains("没有收到击球指令"),"playable ball without input diagnosed");
        var late=Feed();
        while(late.State==RallyState.Play)late.Step(-1,0,true);
        check(late.Film.Explanation.Contains("未到位"),"out-of-reach ball diagnosed separately");
        var dynamicGame=new Singles();
        for(int i=0;i<5;i++)dynamicGame.Brain.BetweenPoints(true,false);
        check(dynamicGame.Level==1,"fixed difficulty stable");
        dynamicGame.Adaptive=true;
        for(int i=0;i<3;i++)dynamicGame.Brain.BetweenPoints(true,true);
        check(dynamicGame.Level==2 && dynamicGame.Difficulty==1,"adaptive changes effective tier only");
        for(int i=0;i<5;i++){
            var test=Feed(9);test.Difficulty=i;
            while(test.State==RallyState.Play)test.Step(0,0,false);
            var film=test.Film;var last=film.At(film.Duration+1);
            int points=test.Points;
            test.Continue();test.Home.X=2.9;
            check(film.Count>10 && last.A.X!=test.Home.X && film.PlayedLevel==i &&
                points==test.Points && !string.IsNullOrEmpty(film.Explanation),"independent point replay tier "+i);
        }
    }
}
