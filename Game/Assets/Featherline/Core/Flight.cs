using System;
using System.Collections.Generic;

namespace Featherline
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
        public bool TapeTouch;
        public static Technique Select(Shot shot,V3 hit)
        {
            if(shot==Shot.Clear)return hit.Y<1.95?Technique.Lift:Technique.Clear;
            if(shot==Shot.Drop)return hit.Z> -2.2?Technique.Net:Technique.Drop;
            return hit.Y<2.12?Technique.Drive:Technique.Smash;
        }
        public Verdict Result;
        public Sample Last { get { return Path[Path.Count-1]; } }
        public static bool Inside(V3 p){return Math.Abs(p.X)<=HalfWidth && p.Z>0 && p.Z<=End;}
        public static double Tape(double x){return 1.524+0.026*x*x/(3.05*3.05);}

        static V3 Accel(V3 v){return new V3(0,-9.81,0)+v*(-Drag*v.Norm);}
        static Sample Advance(Sample s)
        {
            V3 mid=s.V+Accel(s.V)*(Step/2);
            return new Sample(s.P+mid*Step,s.V+Accel(mid)*Step,s.Time+Step);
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
        public static Flight Serve(bool right,bool deep)
        {
            int side=right?1:-1;
            return Solve(new V3(side*.85,1.09,-2.22),Shot.Clear,-side*(deep?1.38:.65),
                deep?6.16:2.45,1,deep?.86:.365);
        }
        // Every athlete plays from negative Z in their own frame.
        public Flight Opposite()
        {
            var copy=new Flight{Peak=Peak,Clearance=Clearance,Result=Result,TapeTouch=TapeTouch};
            foreach(var s in Path)
                copy.Path.Add(new Sample(new V3(-s.P.X,s.P.Y,-s.P.Z),new V3(-s.V.X,s.V.Y,-s.V.Z),s.Time));
            return copy;
        }
        static Flight Solve(V3 origin,Shot shot,double x,double z,double power,double? elevation)
        {
            if(!(power>=0.6 && power<=1.4 && z>0 && z<=9 && Math.Abs(x)<=4)) throw new ArgumentOutOfRangeException();
            double dx=x-origin.X, dz=z-origin.Z, distance=Math.Sqrt(dx*dx+dz*dz);
            // Clear and drop: choose elevation and solve speed. Smash: solve angle at fixed speed.
            bool fast=shot==Shot.Smash;
            double lo=fast ? -0.8 : 1, hi=fast ? 0.25 : 85;
            double angle=shot==Shot.Clear ? 0.72 : 0.155;
            if(shot==Shot.Drop && origin.Y<2.55) angle+=Math.Min(.6,(2.55-origin.Y)*.38);
            if(elevation.HasValue)angle=elevation.Value;
            double speed=origin.Y>=2.7 ? 62 : 36;
            if(fast && origin.Y<2.12){fast=false;lo=1;hi=85;angle=.18+Math.Max(0,1.8-origin.Y)*.37;}
            if(!elevation.HasValue){
                var kind=Select(shot,origin);
                if(kind==Technique.Lift)angle=.84;
                if(kind==Technique.Net || kind==Technique.Drive){
                    double run=Math.Max(.12,-origin.Z)*distance/dz;
                    double slope=(1.63-origin.Y)/run;
                    double minimum=Math.Atan(slope)+.055;
                    angle=kind==Technique.Net?Math.Max(minimum+.12,angle):Math.Max(minimum,.08);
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
            Flight f=new Flight();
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
                            if(f.Clearance<=0)
                            {
                                f.Result=Verdict.Net;
                                f.Path.Add(hit);
                                return f;
                            }
                            // A shallow brush loses speed at the tape. Keep the fixed tick spacing.
                            if(f.Clearance<.018){
                                f.TapeTouch=true;
                                V3 slowed=new V3(hit.V.X*.46,Math.Max(.36,hit.V.Y*.32),hit.V.Z*.42);
                                n=new Sample(hit.P+slowed*(Step*(1-frac)),slowed,n.Time);
                            }
                        }
                    }
                }
                if(ground<=1)
                {
                    Sample hit=Mix(s,n,ground);
                    hit.P=new V3(hit.P.X,0,hit.P.Z);
                    f.Path.Add(hit);
                    f.Result=Inside(hit.P)?Verdict.In:Verdict.Out;
                    return f;
                }
                f.Peak=Math.Max(f.Peak,n.P.Y);
                f.Path.Add(n);s=n;
            }
            throw new InvalidOperationException("No final position");
        }
    }
}
