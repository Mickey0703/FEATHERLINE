using System;
using FeatherLine;
static class RallyChecks {
    static void Check(bool ok,string test){
        if(!ok){Console.WriteLine("FAIL "+test);Environment.Exit(1);}
    }
    static void Main(){
        var hit=new V3(-1,2.4,-4.65);
        var clear=Flight.AimFrom(hit,Shot.Clear,2.22,6.2,1);
        var punch=Flight.Guided(hit,Shot.Clear,2.22,6.2);
        Console.WriteLine("CLEAR normal={0:F3}s/{1:F2}m punch={2:F3}s/{3:F2}m launch={4:F1}m/s",clear.Last.Time,clear.Peak,punch.Last.Time,punch.Peak,punch.Path[0].V.Norm);
        Check(punch.Last.Time<clear.Last.Time*.75 && punch.Peak<clear.Peak && punch.Clearance>1 && punch.Result==Verdict.In,"punch flight");
        Check(!Flight.CanPunch(new V3(0,1.4,-3),2,6) && !Flight.CanPunch(hit,0,6) && !Flight.CanPunch(hit,2,3),"low and central stay safe");
        V3 target=new V3();
        Check(Placement.TryDirect(2.8,6.9,ref target) && !Placement.TryDirect(3,7,ref target),"edge");
        foreach(int sign in new[]{-1,1}){
            double prev=0;
            for(int i=0;i<=300;i++){
                double over=i*.001;
                Check(Placement.TryDirect(sign*(Flight.HalfWidth+over),Flight.End+over,ref target),"drag");
                Check(sign*target.X>=prev && Math.Abs(sign*target.X-Flight.HalfWidth-target.Z+Flight.End)<1e-8,"corner symmetry");
                Check(Flight.Inside(target)==(i<=240),"line hold");
                prev=sign*target.X;
            }
            Check(Placement.TryDirect(sign*2.8,6.82,ref target) && Flight.Inside(target),"protect both lines");
            Check(Placement.TryDirect(sign*2.84,6.95,ref target) && sign*target.X>Flight.HalfWidth &&
                sign*target.X<Flight.HalfWidth+.03 && target.Z>Flight.End && target.Z<Flight.End+.03,"gentle release");
            var snap=Placement.Precision(.5+sign*.48,.985);
            Check(sign*snap.X==Flight.HalfWidth && snap.Z==Flight.End,"precision corner");
            Check(Flight.Inside(Placement.Precision(.5+sign*.485,.988)),"narrower edge bands");
            Check(!Flight.Inside(Placement.Precision(.5+sign*.49,.5)),"deliberate wide shot");
            Check(!Flight.Inside(Placement.Precision(.5,.99)),"deliberate long shot");
            Check(Placement.TryDirect(sign*2.81,6.97,ref target) && sign*target.X==Flight.HalfWidth && target.Z>Flight.End,"independent axes");
            Check(Placement.TryDirect(sign*2.55,6.64,ref target) && target.X==sign*2.55 && target.Z==6.64,"interior");
        }
        foreach(Shot kind in Enum.GetValues(typeof(Shot))){
            foreach(double z in new[]{.15,3,6.7,6.71,7})
            foreach(double x in new[]{-2.89,-2.59,0,2.59,2.60,2.89}){
                var path=Flight.Guided(hit,kind,x,z);
                Check(path.Result==(Flight.Inside(new V3(x,0,z))?Verdict.In:Verdict.Out),"line "+kind+" "+x+" "+z);
            }
        }
        var host=new Singles();var guest=new Singles();host.FriendMatch(1);guest.FriendMatch(1);
        host.Input(Shot.Clear,0,0);guest.Mirror(host.Snapshot());
        host.AcceptControls(guest.Controls(0,0,false,false,false,Shot.Clear,(float)Placement.MaxX,7));
        Check(host.Away.AimX>Flight.HalfWidth && host.Away.AimZ==7,"remote margin");
        int last=10000;
        for(int tier=0;tier<5;tier++){
            int errors=0;var g=new Singles(true,581){Difficulty=tier};
            var p=g.Away;
            for(int i=0;i<10000;i++){
                p.Contact=hit;p.X=-1;p.Energy=100;p.Stroke=(Shot)(i%3);p.AimX=i%2==0?2.1:-2.1;p.AimZ=i%3==0?6.28:i%3==1?1.6:4.15;
                if(g.BotReturn(p,tier).Result!=Verdict.In)errors++;
            }
            Console.WriteLine("BOT tier={0} errors={1}/10000",tier,errors);
            Check(errors<last && errors<400 && (tier!=4 || errors==0),"error distribution");
            last=errors;
        }
        Console.WriteLine("RALLY_PASS");
    }
}
