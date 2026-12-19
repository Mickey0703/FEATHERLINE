using System;
using System.Collections.Generic;

namespace Featherline
{
    public enum RallyState { Serve, Play, Point, Interval, BetweenGames, Final }
    public enum Finish { Winner, Out, Net, ServiceFault }

    public sealed partial class Singles
    {
        public readonly Match Score;
        public readonly Practice Home=new Practice(), Away=new Practice();
        public struct GameScore
        {
            public readonly int A,B;
            public GameScore(int a,int b){A=a;B=b;}
            public override string ToString(){return A+" – "+B;}
        }
        public readonly List<GameScore> Games=new List<GameScore>();
        public int PreviousGames {get{return Number-1;}}
        public RallyState State {get;private set;}
        public int Rally,Longest,TotalA,TotalB,WinnersA,WinnersB;
        public bool LastA,WonA,Service;
        public readonly Opponent Brain=new Opponent();
        public int Difficulty=1;
        public bool Friends,RemoteSprint;
        public double RemoteX,RemoteZ;
        public void RemoteHit(Shot shot,double x,double z){
            if(!Friends)return;
            if(State==RallyState.Serve && !Score.AServes)StartServe(shot==Shot.Clear);
            else if(State==RallyState.Play)Away.Request(shot,x,z);
        }
        public bool Adaptive;
        public int Level {get{return Math.Max(0,Math.Min(4,Difficulty+(Adaptive && Difficulty<4?Brain.Adjustment:0)));}}
        public readonly RallyFilm Film=new RallyFilm();
        public string LastInsight="";
        bool baited;
        public Finish Reason;
        public double Timer;
        public const double BreakIntro=.77;
        public int BreakSeconds {get{return State==RallyState.Interval?15:State==RallyState.BetweenGames?30:0;}}
        public int Remaining {get{return Math.Max(0,BreakSeconds-(int)Math.Max(0,Timer-BreakIntro));}}
        public int Number {get{return Math.Min(3,Games.Count+(Score.GameOver?0:1));}}
        public int Points {get{return TotalA+TotalB;}}
        public bool DeciderBreak {get{return Score.Interval && Score.GamesA==1 && Score.GamesB==1;}}
        public bool NextWins(bool a){
            int own=a?Score.A:Score.B, other=a?Score.B:Score.A;
            return own==20 || (own>=14 && own>other);
        }
        readonly Random rand;
        double wantX,wantZ,delay;
        bool judged,leave;

        public Singles(bool aServes=true,int seed=47)
        {
            Score=new Match(aServes);
            Away.Guided=false;
            rand=new Random(seed);
            Prepare();
        }
        static void Place(Practice p,bool serving,int sign)
        {
            p.NewBall();
            p.X=sign*(serving?.85:1.03);p.Z=serving?-2.63:-3.42;
            p.VX=p.VZ=p.Time=p.Height=0;
            p.Jump=p.Swing=2;p.Path=null;p.Phase=Stage.Ready;p.Armed=null;
        }
        void Prepare()
        {
            double pause=State==RallyState.BetweenGames?42:State==RallyState.Interval?28:8;
            double rest=State==RallyState.BetweenGames?8:State==RallyState.Interval?4:0;
            Home.Rest(pause,rest);Away.Rest(pause,rest);
            ReadyHome=ReadyAway=false;
            baited=false;
            int sign=Score.ServeRight?1:-1;
            Place(Home,Score.AServes,sign);Place(Away,!Score.AServes,sign);
            State=RallyState.Serve;Rally=0;Timer=0;Service=false;
        }

        public static bool Legal(Flight path,bool service,bool right)
        {
            V3 p=path.Last.P;
            return path.Result==Verdict.In && (!service ||
                (p.Z>=1.98 && (right?p.X<=.02:p.X>=-.02)));
        }

        public void Input(Shot shot,double x,double z)
        {
            if(State==RallyState.Serve && Score.AServes)StartServe(shot==Shot.Clear);
            else if(State==RallyState.Play)Home.Request(shot,x,z);
        }
        void StartServe(bool deep)
        {
            bool a=Score.AServes;
            var p=a?Home:Away;
            Flight path=Flight.Serve(Score.ServeRight,deep);
            p.Contact=path.Path[0].P;p.Stroke=deep?Shot.Clear:Shot.Drop;p.Swing=0;
            StartFlight(a,path);
        }
        internal void StartFlight(bool a,Flight path)
        {
            if(Rally==0)Film.Begin();
            State=RallyState.Play;LastA=a;Timer=0;Service=Rally==0;
            Rally++;Longest=Math.Max(Longest,Rally);
            var striker=a?Home:Away;var receiver=a?Away:Home;
            receiver.NewBall();
            striker.Path=path;receiver.Path=path.Opposite();
            striker.Phase=Stage.Returning;receiver.Phase=Stage.Incoming;
            receiver.Landing=receiver.Path.Last.P;
            striker.Time=receiver.Time=0;striker.Armed=receiver.Armed=null;
            judged=leave=false;delay=.27+rand.NextDouble()*.12+(1-Level)*.073;
            Film.Record(this,true);
            // A deep or wide recovery costs time. The computer must brake after its swing.
            if(!a || Service){wantX=Away.X*.33;wantZ=-3.65;}
        }

        // Observe a launched shuttle only after the reaction delay. No player aim or queued strokes.
        void Track()
        {
            if(Away.Phase==Stage.Returning && Away.Swing>.28){
                wantX=Brain.SideBias*(.22+.26*Level);
                wantZ=Brain.ReadDepth(Home.Visible,Level);
            }
            if(Away.Phase==Stage.Incoming && !judged && Timer>=delay){
                judged=true;
                Sample s=Away.Ball;
                var forecast=Flight.Launch(s.P,s.V);
                var estimate=forecast.Last.P;
                leave=Math.Abs(estimate.X)>2.68 || estimate.Z< -6.8;
                if(!Service && !leave && estimate.Z<0){
                    Brain.Resolve(Home.Deceived,Away.VZ,wantZ,estimate.Z);
                    baited|=Brain.Fooled;
                    Brain.Observe(estimate,estimate.Z> -3?Shot.Drop:Shot.Clear);
                }
                wantX=estimate.X+(rand.NextDouble()-.5)*(.52-.08*Level);
                wantZ=estimate.Z-.08;
                // Meet the shuttle at a reachable height instead of chasing its shadow.
                if(Level>=2 && !leave){
                    for(double t=.03;t<forecast.Last.Time;t+=.025){
                        var intercept=forecast.At(t).P;
                        if(intercept.Z>-.15 || intercept.Y>2.52 || intercept.Y<.5)continue;
                        double rx=intercept.X-Away.X,rz=intercept.Z-.32-Away.Z;
                        if(Math.Sqrt(rx*rx+rz*rz)>t*(Level==4?5.65:4.55)+.55)continue;
                        wantX=intercept.X;wantZ=intercept.Z-.32;
                        break;
                    }
                }
            }
            if(Away.Phase==Stage.Incoming && judged && !leave && Away.Ball.P.Z<0 && Away.Ball.P.Y>2.55 && Level>=2)
                Away.Visible=Shot.Smash;
            double dx=wantX-Away.X,dz=wantZ-Away.Z;
            double dist=Math.Sqrt(dx*dx+dz*dz);
            double gain=Math.Max(Level>=3?.48:.93,dist);
            double pace=Away.Phase==Stage.Returning && Away.Swing<.33?.3:.81;
            pace=Math.Min(1,pace*(1+(Level-1)*.13));
            bool rush=Level>=2 && dist>(Level==4?.85:Level==3?1.35:1.95) && Away.Energy>18 &&
                (Away.Phase==Stage.Incoming && judged || Level==4 && Away.Swing>.32);
            Away.Move(pace*dx/gain,pace*dz/gain,rush);
        }

        void Reply()
        {
            var hit=Away.Ball.P;
            // Use local court coordinates. A positive home X is on the computer's left.
            double direction=Math.Abs(Home.X)>.75?Math.Sign(Home.X):(rand.Next(2)==0?-1:1);
            double depth=-Home.Z;
            double roll=rand.NextDouble();
            Shot choice=Shot.Clear;
            double z=5.15+rand.NextDouble()*.98;
            bool pressure=Math.Max(Score.A,Score.B)>=13;
            int level=Level;
            if(level>=3 && Math.Abs(Home.VX)>2.5 && Home.VX*Home.X<0 && rand.NextDouble()<.55)
                direction=-Math.Sign(Home.X);
            double x=direction*Math.Min(2.44,.78+.34*level+rand.NextDouble()*.91);
            // Attack high returns immediately. Vary the line, including attacks at the moving player's body.
            double aggression=.15+.18*level;
            if(level>=3 && (pressure||Home.Energy<38))aggression+=.09;
            // Only inside the short service line. Preserve every decision behind it.
            if(hit.Z>-1.98)aggression*=.88;
            bool overhead=hit.Y>=2.12;
            bool drive=level>=1 && hit.Y>=1.52-.09*level && !overhead && hit.Z>-3.8;
            if(Away.Energy>24-5*level && (overhead || drive) && roll<aggression*(drive?.59+.08*level:1)){
                double lane=rand.NextDouble();
                double target=x;
                if(level>=1 && lane<.16)target=Math.Max(-2.2,Math.Min(2.2,-Home.X-.12*Home.VX));
                else if(level>=2 && lane<.37)target=hit.X<0?-2.1:2.1;
                if(level>=3 && lane>.72)target=direction*2.41;
                double length=Math.Min(6.36,3.32-.4*hit.Z+rand.NextDouble()*1.35);
                var path=Flight.StrokePath(hit,Shot.Smash,target,length,false,36*Away.Explosive,null);
                if(path.Result==Verdict.In && path.Clearance>.045){
                    Away.Request(Shot.Smash,target,length);
                    return;
                }
            }
            if((Away.Energy>24 || level>=2) && hit.Y>1.1 && rand.NextDouble()<(depth>4.3?.38:.12)+.08*level){
                choice=Shot.Drop;
                z=1.36-.16*level+rand.NextDouble()*.85;
                if(level>=2 && hit.Z>-2.2 && Math.Abs(hit.X)>.65)x=-Math.Sign(hit.X)*2.12;
            }
            if(level>=3 && hit.Y<=1.1 && hit.Z>-2.7 && depth>2.4 && roll<.72){
                choice=Shot.Drop;z=.82+.52*roll;x=direction*2.36;
            }
            if(choice==Shot.Clear && level>=2)z=6.12+rand.NextDouble()*.39;
            Away.Request(choice,x,z);
        }

        public void SkipBreak(){
            if(BreakSeconds>0 && Timer>=BreakIntro)Timer=Math.Max(Timer,BreakIntro+BreakSeconds-.36);
        }

        public void Continue()
        {
            if(Home.Height>0 || Away.Height>0)return;
            if(State==RallyState.BetweenGames)Score.NextGame();
            else if(State!=RallyState.Interval && State!=RallyState.Point)return;
            Prepare();
        }

        void FinishPoint(Flight path)
        {
            bool valid=Legal(path,Service,Score.ServeRight);
            WonA=LastA==valid;
            Reason=valid?Finish.Winner:path.Result==Verdict.Net?Finish.Net:
                path.Result==Verdict.Out?Finish.Out:Finish.ServiceFault;
            if(WonA)TotalA++;else TotalB++;
            if(valid){if(WonA)WinnersA++;else WinnersB++;}
            Film.Complete(this,Reason,Level,baited);
            LastInsight=Film.Explanation;
            Brain.BetweenPoints(WonA,Adaptive);
            Score.Point(WonA);Timer=0;
            Home.Phase=Away.Phase=Stage.Rest;Home.Armed=Away.Armed=null;
            if(Score.GameOver){
                Games.Add(new GameScore(Score.A,Score.B));
                State=Score.Finished?RallyState.Final:RallyState.BetweenGames;
            }else State=Score.Interval?RallyState.Interval:RallyState.Point;
        }

        public void Step(double x,double z,bool sprint)
        {
            Timer+=Practice.Tick;
            if(State==RallyState.Serve){
                if(!Friends && !Score.AServes && Timer>=1.45)StartServe(rand.NextDouble()<.54);
                return;
            }
            if(State!=RallyState.Play){
                // Score is locked. Both players still need to land and finish their swings.
                Home.Move(0,0,false);Away.Move(0,0,false);
                if((State==RallyState.Point && Timer>=1.55) ||
                    (BreakSeconds>0 && Remaining==0))Continue();
                return;
            }
            Home.Move(x,z,sprint);
            if(Friends)Away.Move(RemoteX,RemoteZ,RemoteSprint);else Track();
            Film.Record(this,false);
            var hitter=LastA?Home:Away;
            if(Timer>=hitter.Path.Last.Time){FinishPoint(hitter.Path);return;}
            var next=LastA?Away:Home;
            if(!Friends && next==Away && judged && !leave && next.Reached)Reply();
            if(!next.TryContact())return;
            Flight path=next.ReturnFlight();
            if(!Friends && next==Away && Level>=2 && (path.Result!=Verdict.In || path.Clearance<.025)){
                // Recheck the actual shot after stamina cost and slice selection.
                path=Flight.Guided(Away.Contact,Away.Stroke,Away.AimX,Away.AimZ);
                if(path.Result!=Verdict.In || path.Clearance<.02){
                    Away.Stroke=Shot.Clear;Away.Style=Variant.Basic;
                    Away.AimX=0;Away.AimZ=5.65;
                    path=Flight.Guided(Away.Contact,Shot.Clear,0,5.65);
                }
            }
            StartFlight(next==Home,path);
        }
    }
}
