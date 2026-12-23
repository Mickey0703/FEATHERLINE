using System;
using FeatherLine;

static class CampusChecks
{
    static void Check(bool ok,string name){if(!ok){Console.WriteLine("FAIL "+name);Environment.Exit(1);}}
    static void Main(){
        for(int seed=0;seed<100;seed++){
            var s=CampusSeason.Create("card",seed,false,true,true);
            Check(!s.Sign(1) && !s.Finish(1,WeekAction.Rest,0,0) && !s.Finish(1,WeekAction.Test,11,0),"test required");
            Check(s.Finish(1,WeekAction.Test,7,0) && s.potential==9,"placement");
            Check(!s.Finish(2,WeekAction.Match,2,2) && s.Finish(2,WeekAction.Match,0,2) && !s.starter,"bench");
            Check(s.Sign(2) && !s.Sign(1) && s.Finish(3,WeekAction.Match,2,1) && s.starter,"retry");
            Check(s.cash==440 && s.wins[4]==1 && s.losses[4]==1,"contract");
            Check(s.Finish(4,WeekAction.Match,2,1) && s.cash==730,"payout");
            Check(!s.Finish(4,WeekAction.Match,2,1) && s.cash==730 && s.points[0]==3,"duplicate");
            Check(s.Finish(5,WeekAction.Train,0,0) && s.cash==680 && s.potential==12+s.talent,"train");
            Check(s.Finish(6,WeekAction.Rest,0,0) && s.points[2]>=3,"forfeit");
            Check(s.Finish(7,WeekAction.Rest,0,0) && s.fatigue==10,"rest");
            Check(s.Finish(8,WeekAction.Match,2,0) && s.points[0]==6,"league");
            Check(s.points[0]+s.points[1]+s.points[2]+s.points[3]==18,"round robin");
            Check(s.Finish(9,WeekAction.Match,2,0) && s.qualified && s.wins[1]==2,"rival");
            Check(s.Finish(10,WeekAction.Match,2,0) && s.Done && s.pro && s.Valid(),"pro");
            int sum=300;foreach(int delta in s.balance)sum+=delta;
            Check(sum==s.cash && !s.Finish(11,WeekAction.Rest,0,0),"ledger");
        }
        var t=CampusSeason.Create("card",3,true,false,false);
        t.Finish(1,WeekAction.Test,0,0);
        while(t.week<9)Check(t.Finish(t.week,WeekAction.Rest,0,0),"skip");
        Check(!t.Sign(1) && t.Finish(9,WeekAction.Match,1,2) && !t.CanPlay && !t.qualified,"deadline");
        t.injured=true;
        Check(!t.Allowed(WeekAction.Train) && t.Finish(10,WeekAction.Rest,0,0) && !t.injured && t.Done,"recovery");
        Console.WriteLine("CAMPUS_CORE_PASS 100 seasons + elimination");
    }
}
