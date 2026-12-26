using System;
using System.Collections.Generic;

namespace FeatherLine
{
    public enum Shot { Clear, Drop, Smash }
    public enum Technique { Clear, Lift, Drop, Net, Smash, Drive }
    public enum Verdict { In, Out, Net }

    // Forward is +Z, the floor is Y=0 and the net lies on Z=0. All distances in metres.
    public struct V3
    {
        public readonly double X,Y,Z;
        public V3(double x,double y,double z) { X=x; Y=y; Z=z; }
        public double Norm { get { return Math.Sqrt(X*X+Y*Y+Z*Z); } }
        public static V3 operator +(V3 a,V3 b){return new V3(a.X+b.X,a.Y+b.Y,a.Z+b.Z);}
        public static V3 operator *(V3 a,double k){return new V3(a.X*k,a.Y*k,a.Z*k);}
        public static V3 Mix(V3 a,V3 b,double f){return a*(1-f)+b*f;}
    }

    public struct Sample
    {
        public V3 P,V;
        public double Time;
        public Sample(V3 p,V3 v,double t){P=p;V=v;Time=t;}
    }

    public sealed class Flight
    {
        public const double Step=1.0/240, Drag=0.205, HalfWidth=2.59, End=6.7;
        public static readonly V3 Origin=new V3(0,2.82,-4.65);
        public readonly List<Sample> Path=new List<Sample>();
        public double Peak, Clearance=double.NaN;
        public bool TapeTouch,Spinning;
        public Sample? NetContact;
        public V3 ExitVelocity;
        public static Technique Select(Shot shot,V3 hit)
        {
            if(shot==Shot.Clear)return hit.Y<1.95?Technique.Lift:Technique.Clear;
            if(shot==Shot.Drop)return hit.Z> -2.2?Technique.Net:Technique.Drop;
            return hit.Y<2.12?Technique.Drive:Technique.Smash;
        }
        internal bool StandardFlight;
        public Verdict Result;
        public Sample Last { get { return Path[Path.Count-1]; } }
        public static bool Inside(V3 p){return Math.Abs(p.X)<=HalfWidth && p.Z>0 && p.Z<=End;}
        public static double Tape(double x){return 1.524+0.026*x*x/(3.05*3.05);}

        static V3 Accel(V3 v){return new V3(0,-9.81,0)+v*(-Drag*v.Norm);}
        static Sample Advance(Sample s,double dt=Step)
        {
            V3 mid=s.V+Accel(s.V)*(dt/2);
            return new Sample(s.P+mid*dt,s.V+Accel(mid)*dt,s.Time+dt);
        }
        static Sample Mix(Sample a,Sample b,double f)
        {
            return new Sample(V3.Mix(a.P,b.P,f),V3.Mix(a.V,b.V,f),a.Time+(b.Time-a.Time)*f);
        }
        public Sample At(double t)
        {
            if(t<=0) return Path[0];
            if(t>=Last.Time) return Last;
            int i=Math.Min((int)(t/Step),Path.Count-2);
            Sample a=Path[i],b=Path[i+1];
            if(NetContact.HasValue){
                var impact=NetContact.Value;
                if(a.Time<impact.Time && b.Time>=impact.Time){
                    if(t<impact.Time)b=impact;
                    else a=new Sample(impact.P,ExitVelocity,impact.Time);
                }
            }
            return Mix(a,b,(t-a.Time)/(b.Time-a.Time));
        }

        // Find a shot for the intended ground distance before testing net interception.
        static double Range(double height,V3 velocity)
        {
            Sample s=new Sample(new V3(0,height,0),velocity,0);
            for(int i=0;i<2400;i++)
            {
                Sample n=Advance(s);
                if(n.P.Y<=0) return Mix(s,n,s.P.Y/(s.P.Y-n.P.Y)).P.Z;
                s=n;
            }
            throw new InvalidOperationException("No ground crossing");
        }
        public static Flight Aim(Shot shot,double x,double z,double power)
        {
            return AimFrom(Origin,shot,x,z,power);
        }
        public static Flight AimFrom(V3 origin,Shot shot,double x,double z,double power)
        {
            return Solve(origin,shot,x,z,power,null);
        }
        // Try the requested stroke first. If blocked, raise its trajectory and solve
        // the launch speed again for the SAME destination. No in-flight steering.
        public static Flight Guided(V3 origin,Shot shot,double x,double z)
        {
            return StrokePath(origin,shot,x,z,true,0,null);
        }
        // A high, early contact can drive the shuttle past an opponent's shoulder.
        public static bool CanPunch(V3 hit,double x,double z){
            return hit.Y>=1.95 && hit.Z<=-1.8 && z>=5.45 && Math.Abs(x)>=1.35;
        }
        public static double PunchAngle(V3 hit,double x,double z){
            double depth=Math.Min(1,(z-5.45)/.8),width=Math.Min(1,(Math.Abs(x)-1.35)/.85);
            return .29-.062*depth-.060*width+Math.Max(0,2.38-hit.Y)*.18;
        }
        public static Flight StrokePath(V3 origin,Shot shot,double x,double z,bool guided,double pace,double? elevation)
        {
            if(shot==Shot.Clear && !elevation.HasValue && CanPunch(origin,x,z))elevation=PunchAngle(origin,x,z);
            if(!guided)return Solve(origin,shot,x,z,1,elevation,pace);
            x=Math.Max(-Placement.MaxX,Math.Min(Placement.MaxX,x));
            z=Math.Max(.01,Math.Min(Placement.MaxZ,z));
            // Reserve sub-millimetre tolerance on the intended side of each line.
            x=Math.Sign(x)*LineTarget(Math.Abs(x),HalfWidth);
            z=LineTarget(z,End);
            Flight direct=Solve(origin,shot,x,z,1,elevation,pace);
            if(direct.Clearance>=.105 && Matches(direct,x,z))return direct;
            double depth=-origin.Z;
            double dx=x-origin.X,dz=z+depth;
            double d=Math.Sqrt(dx*dx+dz*dz);
            double netDistance=d*depth/dz;
            // Seed the search with the slope from a parabola through the tape
            // and target. Aerodynamic drag changes this slope, so verify by integrating.
            double slope=((1.73-origin.Y)/netDistance+origin.Y*netDistance/(d*d))/(1-netDistance/d);
            double angle=Math.Atan(slope);
            if(shot==Shot.Clear)angle=Math.Max(.57,angle);
            double low=-.62,high=1.554;
            for(int i=0;i<11;i++){
                angle=Math.Min(high,Math.Max(low,angle));
                Flight candidate=Solve(origin,shot,x,z,1,angle);
                if(candidate.Clearance>=.085 && Matches(candidate,x,z))return candidate;
                if(candidate.Result!=Verdict.Net && !Matches(candidate,x,z))high=angle;
                else low=angle;
                angle=(low+high)*.5;
            }
            // A very tight net target can require a steeper descent than a flat
            // stroke can produce. Use a cut return with stronger forward drag.
            return CutReturn(origin,x,z);
        }
        // For flat exchanges, find the lowest playable launch angle at the
        // selected range. A defensive block trades pace for more tape clearance.
        internal static Flight FlatReturn(V3 hit,Shot shot,double x,double z,Variant kind,bool backhand){
            x=Math.Sign(x)*LineTarget(Math.Min(Math.Abs(x),Placement.MaxX),HalfWidth);
            z=LineTarget(Math.Max(.01,Math.Min(Placement.MaxZ,z)),End);
            double gap=kind==Variant.Spin?.045:kind==Variant.Block?.17:.09;
            if(backhand && kind==Variant.Drive)gap+=.045;
            double close=Math.Max(0,Math.Min(1,(hit.Z+2.6)/1.3));
            gap+=close*(kind==Variant.Drive?.12:kind==Variant.Block?.065:.028);
            double lo=-.48,hi=1.42;
            Flight best=null;
            for(int i=0;i<10;i++){
                double angle=(lo+hi)*.5;
                var f=Solve(hit,shot,x,z,1,angle);
                if(f.Clearance>=gap && Matches(f,x,z)){
                    hi=angle;best=f;
                }else lo=angle;
            }
            if(best==null)best=Guided(hit,shot,x,z);
            best.Spinning=kind==Variant.Spin;
            return best;
        }
        static Flight CutReturn(V3 origin,double x,double z)
        {
            // Solve both components before launch. Linear damping in Y gives
            // terminal speed 6.54 m/s. The curved descent still ends at the cursor.
            const double b=1.5, terminal=9.81/b;
            double frac=-origin.Z/(z-origin.Z);
            double duration=1.32;
            double heightScale=0,arrival=0;
            for(int i=0;i<18;i++){
                heightScale=(terminal*duration-origin.Y)/(1-Math.Exp(-b*duration));
                // Use a slow, rising lift at the foot of the net.
                arrival=Math.Max(.16,Math.Min(.62,frac))*duration;
                if(origin.Y+heightScale*(1-Math.Exp(-b*arrival))-terminal*arrival>1.74)break;
                duration+=.08;
            }
            double kLo=.00001,kHi=18;
            for(int i=0;i<28;i++){
                double mid=(kLo+kHi)/2;
                if((1-Math.Exp(-mid*arrival))/(1-Math.Exp(-mid*duration))<frac)kLo=mid;
                else kHi=mid;
            }
            double k=kHi, norm=1-Math.Exp(-k*duration);
            // In tight lifts the horizontal component builds up during the initial turn.
            double turn=frac<.16?Math.Log(frac)/Math.Log(.16):1;
            var f=new Flight{Result=Inside(new V3(x,0,z))?Verdict.In:Verdict.Out};
            for(int i=0;;i++){
                double t=Math.Min(duration,i*Step),u=t/duration;
                double e=Math.Exp(-k*t),v=Math.Exp(-b*t);
                double a=turn>1?Math.Pow(u,turn):(1-e)/norm;
                double speed=turn>1?turn*Math.Pow(u,turn-1)/duration:k*e/norm;
                V3 p=new V3(origin.X+(x-origin.X)*a,t==duration?0:origin.Y+heightScale*(1-v)-terminal*t,origin.Z+(z-origin.Z)*a);
                V3 velocity=new V3((x-origin.X)*speed,heightScale*b*v-terminal,(z-origin.Z)*speed);
                if(i>0 && f.Last.P.Z<0 && p.Z>=0){
                    var cross=V3.Mix(f.Last.P,p,-f.Last.P.Z/(p.Z-f.Last.P.Z));
                    f.Clearance=cross.Y-Tape(cross.X);
                }
                f.Path.Add(new Sample(p,velocity,t));
                f.Peak=Math.Max(f.Peak,p.Y);
                if(t==duration)break;
            }
            return f;
        }
        static double LineTarget(double value,double limit){
            return value<=limit+1e-6?Math.Min(limit-.0001,value):Math.Max(limit+.0001,value);
        }
        static bool Matches(Flight f,double x,double z){
            return f.Result!=Verdict.Net && (f.Result==Verdict.In)==Inside(new V3(x,0,z)) && Math.Abs(f.Last.P.X-x)<.002 && Math.Abs(f.Last.P.Z-z)<.002;
        }
        public static Flight Serve(bool right,bool deep)
        {
            int side=right?1:-1;
            return Solve(new V3(side*.85,1.09,-2.22),Shot.Clear,-side*(deep?1.38:.65),
                deep?6.16:2.45,1,deep?.86:.365);
        }
        // Every athlete plays from negative Z in their own frame.
        public Flight Opposite()
        {
            var copy=new Flight{Spinning=Spinning,StandardFlight=StandardFlight,Peak=Peak,Clearance=Clearance,Result=Result,TapeTouch=TapeTouch};
            if(NetContact.HasValue){
                Sample n=NetContact.Value;
                copy.NetContact=new Sample(new V3(-n.P.X,n.P.Y,0),new V3(-n.V.X,n.V.Y,-n.V.Z),n.Time);
                copy.ExitVelocity=new V3(-ExitVelocity.X,ExitVelocity.Y,-ExitVelocity.Z);
            }
            foreach(var s in Path)
                copy.Path.Add(new Sample(new V3(-s.P.X,s.P.Y,-s.P.Z),new V3(-s.V.X,s.V.Y,-s.V.Z),s.Time));
            return copy;
        }
        static Flight Solve(V3 origin,Shot shot,double x,double z,double power,double? elevation,double pace=0)
        {
            if(!(power>=0.6 && power<=1.4 && z>0 && z<=9 && Math.Abs(x)<=4)) throw new ArgumentOutOfRangeException();
            double dx=x-origin.X, dz=z-origin.Z, distance=Math.Sqrt(dx*dx+dz*dz);
            // Clear and drop: choose elevation and solve speed. Smash: solve angle at fixed speed.
            bool fast=shot==Shot.Smash && !elevation.HasValue;
            double lo=fast ? -0.8 : 1, hi=fast ? 0.25 : 85;
            double angle=shot==Shot.Clear ? 0.72 : 0.155;
            if(shot==Shot.Drop && origin.Y<2.55) angle+=Math.Min(.6,(2.55-origin.Y)*.38);
            double speed=pace>0?pace:origin.Y>=2.7 ? 62 : 36;
            // Let the range solver recover the same landing point at reduced pace.
            double front=Math.Max(0,Math.Min(1,(origin.Z+2.6)/1.4));
            if(fast && origin.Y>=2.12)speed*=1-.23*front;
            if(fast && origin.Y<2.12){fast=false;lo=1;hi=85;angle=.18+Math.Max(0,1.8-origin.Y)*.37;}
            if(elevation.HasValue)angle=elevation.Value;
            else {
                var kind=Select(shot,origin);
                if(kind==Technique.Lift)angle=.84;
                if(kind==Technique.Net || kind==Technique.Drive){
                    double run=Math.Max(.12,-origin.Z)*distance/dz;
                    double slope=(1.63-origin.Y)/run;
                    double minimum=Math.Atan(slope)+.055;
                    angle=kind==Technique.Net?Math.Max(minimum+.12,angle)+front*.045:Math.Max(minimum,.08);
                    angle=Math.Min(angle,1.16);
                }
            }
            for(int i=0;i<21;i++)
            {
                double m=(lo+hi)/2;
                if(fast) angle=m; else speed=m;
                if(Range(origin.Y,new V3(0,speed*Math.Sin(angle),speed*Math.Cos(angle)))<distance) lo=m;
                else hi=m;
            }
            double forward=speed*power*Math.Cos(angle);
            return Launch(origin,new V3(forward*dx/distance,speed*power*Math.Sin(angle),forward*dz/distance));
        }
        public static Flight Launch(V3 p,V3 v)
        {
            Flight f=new Flight{StandardFlight=true};
            Sample s=new Sample(p,v,0);
            f.Path.Add(s); f.Peak=p.Y;
            for(int i=0;i<2400;i++)
            {
                Sample n=Advance(s);
                double ground=n.P.Y<=0 ? s.P.Y/(s.P.Y-n.P.Y) : double.PositiveInfinity;
                if(s.P.Z<0 && n.P.Z>=0)
                {
                    double frac=-s.P.Z/(n.P.Z-s.P.Z);
                    if(frac<=ground)
                    {
                        Sample hit=Mix(s,n,frac);
                        if(Math.Abs(hit.P.X)<=3.05)
                        {
                            f.Clearance=hit.P.Y-Tape(hit.P.X);
                            if(f.Clearance<.018){
                                f.NetContact=hit;
                                f.TapeTouch=f.Clearance>0;
                                // The mesh absorbs most of the normal momentum. A glancing
                                // tape strike retains forward travel. Integrate the unused substep.
                                if(f.TapeTouch){
                                    f.ExitVelocity=new V3(hit.V.X*.46,Math.Max(.36,hit.V.Y*.32),hit.V.Z*.42);
                                }else{
                                    f.Result=Verdict.Net;
                                    f.ExitVelocity=new V3(hit.V.X*.13,Math.Min(1.2,hit.V.Y*.16),-Math.Min(1.35,hit.V.Z*.047));
                                }
                                s=new Sample(hit.P,f.ExitVelocity,hit.Time);
                                n=Advance(s,Step*(1-frac));
                                ground=n.P.Y<=0 ? s.P.Y/(s.P.Y-n.P.Y) : double.PositiveInfinity;
                            }
                        }
                    }
                }
                if(ground<=1)
                {
                    Sample hit=Mix(s,n,ground);
                    hit.P=new V3(hit.P.X,0,hit.P.Z);
                    f.Path.Add(hit);
                    if(f.Result!=Verdict.Net)f.Result=Inside(hit.P)?Verdict.In:Verdict.Out;
                    return f;
                }
                f.Peak=Math.Max(f.Peak,n.P.Y);
                f.Path.Add(n);s=n;
            }
            throw new InvalidOperationException("No final position");
        }
    }
}
