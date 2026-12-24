using System;
using FeatherLine;
static class ChallengeChecks {
    static void Main(){
        foreach(Drill mode in new[]{Drill.Deep,Drill.Short,Drill.Alternate,Drill.Sideline}){
            var p=new Practice{Mode=mode};
            for(int i=0;i<7000 && !p.Complete;i++){
                if(p.Phase==Stage.Incoming && p.Reached && p.Attempts!=3){
                    var g=p.Goal;
                    p.Request(g.Z>3?Shot.Clear:Shot.Drop,p.Attempts==7?-g.X:g.X,g.Z);
                }
                p.Step(0,0,false);
            }
            Console.WriteLine("{0} goals={1} best={2} chain={3} attempts={4}",mode,p.Targets,p.BestChain,p.Chain,p.Attempts);
            if(!p.Complete || p.Targets!=8 || p.BestChain!=3 || p.Chain!=3)Environment.ExitCode=1;
        }
    }
}
