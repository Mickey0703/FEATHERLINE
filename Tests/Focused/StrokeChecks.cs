using System;
using FeatherLine;
static class StrokeChecks {
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
    static Practice Hit(Shot shot,double speed,double height,double depth,double target,bool left=false,int run=0){
        var p=new Practice{LeftHanded=left,AttackRun=run,Phase=Stage.Incoming,X=0,Z=-depth-.3};
        p.Path=Flight.Launch(new V3(.48,height,-depth),new V3(0,0,-speed));
        p.Request(shot,.7,target);
        Check(p.TryContact(),"contact");
        p.Path=p.ReturnFlight();
        Check(p.Path.Result==Verdict.In && Math.Abs(p.Path.Last.P.Z-target)<.003,"target");
        return p;
    }
    static void Main(){
        var right=Hit(Shot.Smash,12,2.31,3,4.7);
        var left=Hit(Shot.Smash,12,2.31,3,4.7,true);
        Check(!right.Backhand && left.Backhand && right.Path.Path[0].V.Norm>left.Path.Path[0].V.Norm,"hand");
        var spin=Hit(Shot.Drop,4,1.48,1.05,1.22);
        var block=Hit(Shot.Drop,22,1.48,1.05,1.22,false,2);
        var drive=Hit(Shot.Smash,22,1.78,2.5,5,false,1);
        Console.WriteLine("spin gap {0:F3} block gap {1:F3} drive gap {2:F3} drive speed {3:F2}",spin.Path.Clearance,block.Path.Clearance,drive.Path.Clearance,drive.Path.Path[0].V.Norm);
        Check(spin.Style==Variant.Spin && spin.Path.Spinning && spin.Path.Clearance>.03 && spin.Path.Clearance<.09,"spin");
        Check(block.Style==Variant.Block && block.Path.Clearance>spin.Path.Clearance && block.AttackRun==0,"block");
        Check(drive.Style==Variant.Drive && drive.AttackRun==2 && drive.Path.Clearance>.07 && drive.Path.Clearance<.16,"follow up");
        var closeDrive=Hit(Shot.Smash,22,1.78,1.05,4.7);
        var closeSmash=Hit(Shot.Smash,22,2.5,1.05,4.7);
        var deepSmash=Hit(Shot.Smash,22,2.5,4,4.7);
        Check(closeDrive.Path.Last.Time>.62 && closeDrive.Path.Last.Time<.8,"reaction time at the net");
        Check(closeSmash.Path.Path[0].V.Norm<deepSmash.Path.Path[0].V.Norm*.85 &&
            Math.Abs(deepSmash.Path.Path[0].V.Norm-36)<.001,"front court taper");
        var host=new Singles{Rally=1,SyncChances=true};host.FriendMatch(1);
        var guest=new Singles();guest.FriendMatch(1);
        host.Home.Style=spin.Style;host.Home.Backhand=true;host.Home.LeftHanded=true;
        host.StartFlight(true,spin.Path);guest.Mirror(host.Snapshot());
        Check(guest.Away.LeftHanded && guest.Away.Backhand && guest.Home.Path.Spinning && guest.Away.Style==Variant.Spin,"spin sync");
        host.Away.Style=drive.Style;host.Away.AttackRun=2;
        host.StartFlight(false,drive.Path);guest.Mirror(host.Snapshot());
        Check(guest.Home.Style==Variant.Drive && guest.Home.AttackRun==2 && !guest.Home.Path.Spinning,"drive sync");
        Console.WriteLine("STROKE_PASS");
    }
}
