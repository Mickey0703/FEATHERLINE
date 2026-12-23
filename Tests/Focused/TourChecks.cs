using System;
using FeatherLine;

static class TourChecks {
    static void Check(bool ok,string label){if(!ok){Console.WriteLine("FAIL "+label);Environment.Exit(1);}}
    static void Main(){
        for(int seed=0;seed<30;seed++){
            var a=WorldTour.Start("WU","card",seed,null);
            var b=WorldTour.Start("WU","card",seed,null);
            Check(a.PlayerMatch && a.Near==0 && a.Order()[7]==0,"opening seed");
            Check(!a.Settle(0,2,2) && !a.Settle(0,1,0),"illegal result");
            int money=0;
            for(int m=0;m<420;m++){
                int award=a.Award;
                bool player=a.PlayerMatch;
                int oldWins=0;foreach(int k in a.wins)oldWins+=k;
                Check(a.Valid() && a.Simulate(m) && b.Simulate(m),"advance");
                int newWins=0;foreach(int k in a.wins)newWins+=k;
                if(player && newWins>oldWins)money+=award*5;
                Check(!a.Settle(m,2,0) && a.cash==money && a.serial==m+1,"duplicate");
                Check(a.news[0]==b.news[0] && a.A==b.A && a.B==b.B,"replay");
            }
            Check(a.Valid() && a.champions.Length==60 && a.leaders.Length==10 && a.Year==2038,"history");
        }
        for(int seed=0;seed<4;seed++){
            var g=new Singles(true,seed){Difficulty=seed};
            for(int k=0;k<240000 && g.State!=RallyState.Final;k++){
                if(g.BreakSeconds>0)g.SkipBreak();
                g.SpectateStep(seed+1,seed%3);
            }
            var f=g.Film;
            Check(g.State==RallyState.Final && f.Total==g.Points && g.TotalA>0 && g.TotalB>0,"spectator");
            for(int i=0;i<f.Total;i++){
                f.Select(i);
                Check(f.Count>0 && f.At(0).Rally==1 && f.At(f.Duration+.001).Rally==f.Current.shots,"whole point");
            }
            f.Select(f.Suggest());
            Check(g.TotalB==0 || (!f.Current.won && f.Samples(f.Current.drill)>0),"advice");
            var drill=f.Current.drill;
            f.Select(f.NextExample(1));Check(f.Current.drill==drill,"seek");
            Console.WriteLine("AI "+g.TotalA+"-"+g.TotalB+" points="+f.Total+" coach="+drill);
        }
        Console.WriteLine("TOUR_PASS 300 seasons, 12600 fixtures, 4 spectator matches");
    }
}
