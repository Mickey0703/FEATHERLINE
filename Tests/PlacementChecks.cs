using System;
using FeatherLine;
static class PlacementChecks
{
    public static void Run(Action<bool,string> check){
        int cases=0,before=0,after=0,net=0,miss=0;
        double maxError=0;
        foreach(double z in new[]{-.55,-1.5,-3.4,-5.9,-6.8})
        foreach(double x in new[]{-2.3,0,2.3})
        foreach(double y in new[]{.65,1.35,2.25,2.9})
        foreach(Shot kind in Enum.GetValues(typeof(Shot)))
        foreach(double u in new[]{.05,.5,.95})
        foreach(double v in new[]{.05,.5,.95}){
            var hit=new V3(x,y,z);
            V3 target=Placement.Precision(u,v);
            var raw=Flight.AimFrom(hit,kind,target.X,target.Z,1);
            var f=Flight.Guided(hit,kind,target.X,target.Z);
            cases++;
            if(raw.Result==Verdict.In && (raw.Last.P+target*(-1)).Norm<.05)before++;
            double error=(f.Last.P+target*(-1)).Norm;
            maxError=Math.Max(maxError,error);
            if(f.Result==(Flight.Inside(target)?Verdict.In:Verdict.Out) && error<.05)after++;
            else if(miss++<5)Console.WriteLine("miss {0} ({1},{2},{3}) => ({4},{5}) {6:F3} {7:F3}",kind,x,y,z,target.X,target.Z,f.Clearance,error);
            if(f.Result==Verdict.Net)net++;
        }
        Console.WriteLine("TARGET within 5 cm: original={0}/{1} guided={2}/{1} net={3} maxError={4:F4}m",before,cases,after,net,maxError);
        check(after==cases && net==0,"guided return respects precision targets on both sides of the lines");
        check(Placement.Precision(-1,4).X==-Placement.MaxX && Placement.Precision(-1,4).Z==Placement.MaxZ,"precision capped at the external margin");
        check(Placement.Smart(Shot.Drop,-1).Z<Placement.Smart(Shot.Smash,-1).Z &&
            Placement.Smart(Shot.Smash,1).Z<Placement.Smart(Shot.Clear,1).Z,"automatic depth follows stroke");
        var train=new Practice();
        while(train.Phase==Stage.Ready)train.Step(0,0,false);
        train.Request(Shot.Clear,9,8);
        check(train.AimX==Placement.MaxX && train.AimZ==Placement.MaxZ,"buffered target limited to external margin");
        V3 previous=new V3();
        check(Placement.TryDirect(2.55,6.64,ref previous) && previous.X==2.55 && previous.Z==6.64,"direct precision close to lines");
        check(!Placement.TryDirect(0,-2,ref previous) && !Placement.TryDirect(3,4,ref previous) &&
            !Placement.TryDirect(0,10,ref previous) && previous.X==2.55 && previous.Z==6.64,"invalid pointer preserves last target");
        int edgeCases=0,edgeHits=0;
        foreach(double originZ in new[]{-.08,-.55,-3.4,-6.8})
        foreach(double originX in new[]{-2.3,0,2.3})
        foreach(double height in new[]{.49,1.32,2.2,2.85})
        foreach(var shot in new[]{Shot.Clear,Shot.Drop,Shot.Smash})
        foreach(double targetX in new[]{-2.59,0,2.59})
        foreach(double targetZ in new[]{.08,.5,6.7}){
            Flight f=Flight.Guided(new V3(originX,height,originZ),shot,targetX,targetZ);
            edgeCases++;
            if(f.Clearance>0 && f.Result==Verdict.In && (f.Last.P+new V3(-targetX,0,-targetZ)).Norm<.05)edgeHits++;
        }
        Console.WriteLine("DIRECT edges within 5 cm: {0}/{1}",edgeHits,edgeCases);
        check(edgeCases==edgeHits,"tight net, lines and deep corners with clearance");
    }
}
