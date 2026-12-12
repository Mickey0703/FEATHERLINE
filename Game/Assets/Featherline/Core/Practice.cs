using System;

namespace Featherline
{
    public enum Stage { Ready, Incoming, Returning, Rest }
    public enum Drill { Centre, Corners, Shuffle }
    public sealed class Practice
    {
        public const double Tick=1.0/120;
        public static readonly V3 Machine=new V3(0,1.78,4.85);
        public double X,Z=-4.35,VX,VZ,Height,Time,Clock,Stride;
        public double Swing=2,Jump=2;
        public V3 Contact,Landing;
        public Shot? Armed;
        public Shot Stroke;
        public Stage Phase;
        public Drill Mode;
        public int Hits,In,Attempts,Streak,Best;
        public Flight Path;
        public Sample Ball {get {return Path==null?new Sample(Machine,new V3(0,0,-1),0):Path.At(Time);}}
        public bool Reached {get {return CanReach(Ball.P);}}
        public bool Returned {get;private set;}
        public double AimX,AimZ;
        public double ReadyTime=1.4;
        double buffer;
        readonly Random random=new Random(612);
        static readonly double[,] corners={{-1.92,5.85},{1.92,5.85},{-1.70,2.25},{1.70,2.25}};
        static double Clamp(double x,double lo,double hi){return Math.Max(lo,Math.Min(hi,x));}

        public void Request(Shot choice,double x,double z)
        {
            if(Phase!=Stage.Incoming)return;
            Armed=choice;
            buffer=.44;
            AimX=Clamp(x,-3.1,3.1);AimZ=Clamp(z,.45,7.15);
        }
        public void Leap(){if(Jump>.72)Jump=0;}

        void Feed()
        {
            int i=Attempts%4;
            double x=0,z=4.78;
            if(Mode==Drill.Corners){x=corners[i,0];z=corners[i,1];}
            if(Mode==Drill.Shuffle){x=random.NextDouble()*4.4-2.2;z=2.25+random.NextDouble()*3.85;}
            V3 start=new V3(0,Machine.Y,-Machine.Z);
            Flight solve=Flight.AimFrom(start,Shot.Clear,x,z,1);
            V3 v=solve.Path[0].V;
            Path=Flight.Launch(Machine,new V3(v.X,v.Y,-v.Z));
            Landing=Path.Last.P;Attempts++;Time=0;Returned=false;Phase=Stage.Incoming;
        }
        bool CanReach(V3 p)
        {
            double dx=p.X-X,dz=p.Z-Z-.29;
            double dy=p.Y-Height-1.48;
            return Phase==Stage.Incoming && p.Z<-.03 && p.Y>.42+Height &&
                dx*dx+dz*dz+dy*dy<1.55 && p.Z>Z-.55 && p.Y<=2.58+Height;
        }
        public void Move(double horizontal,double forward,bool sprint)
        {
            double speed=(sprint?5.9:4.35)/Math.Max(1,Math.Sqrt(horizontal*horizontal+forward*forward));
            double ax=horizontal*speed-VX,az=forward*speed-VZ;
            double correction=Math.Min(1,Tick*(Height>0?5:27)/Math.Max(.001,Math.Sqrt(ax*ax+az*az)));
            VX+=ax*correction;VZ+=az*correction;
            X=Clamp(X+VX*Tick,-3.45,3.45);Z=Clamp(Z+VZ*Tick,-7.28,-.38);
            if(Math.Abs(X)>=3.45)VX=0;
            if(Z<=-7.28||Z>=-.38)VZ=0;
            Stride+=Math.Sqrt(VX*VX+VZ*VZ)*Tick*4.3;
            Jump+=Tick;Height=Math.Max(0,5.5*Jump*(.59-Jump));
            Swing+=Tick;Time+=Tick;Clock+=Tick;
        }
        public bool TryContact()
        {
            if(Phase!=Stage.Incoming || !Armed.HasValue)return false;
            buffer-=Tick;
            if(Reached){
                Stroke=Armed.Value;Contact=Ball.P;Swing=0;Hits++;Returned=true;
                Armed=null;return true;
            }
            if(buffer<=0)Armed=null;
            return false;
        }
        public void Step(double horizontal,double forward,bool sprint)
        {
            Move(horizontal,forward,sprint);
            if(Phase==Stage.Ready || Phase==Stage.Rest){
                if(Time>=(Phase==Stage.Ready?ReadyTime:1.04))Feed();
                return;
            }
            if(TryContact()){
                Path=Flight.AimFrom(Contact,Stroke,AimX,AimZ,1);
                Phase=Stage.Returning;Time=0;
                return;
            }
            if(Time>=Path.Last.Time){
                Armed=null;
                if(Returned && Path.Result==Verdict.In){In++;Streak++;Best=Math.Max(Best,Streak);}
                else Streak=0;
                Phase=Stage.Rest;Time=0;
            }
        }
    }
}
