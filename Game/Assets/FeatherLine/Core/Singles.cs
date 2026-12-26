using System;
using System.Collections.Generic;

namespace FeatherLine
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
        public int Difficulty=1,AwayStyle;
        const int Attack=1,RallyControl=2,Counter=3,NetPlay=4,Speed=5,Disguise=6;
        public bool Friends,RemoteSprint;
        public double RemoteX,RemoteZ;
        public void RemoteHit(Shot shot,double x,double z){
            if(!Friends)return;
            if(State==RallyState.Serve && !Score.AServes)StartServe(shot==Shot.Clear);
            else if(State==RallyState.Play)Away.Request(shot,x,z);
        }
        public bool Adaptive;
        public int Level {get{return Math.Max(0,Math.Min(4,Difficulty+(Adaptive && Difficulty<4?Brain.Adjustment:0)));}}
        public RallyFilm Film {get;private set;}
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
        public bool NextWins(bool a){return Score.CanClose(a);}
        readonly Random rand,execution,preparation;
        bool showAttack;
        public int ErrorTier=-1;
        double wantX,wantZ,nearX,nearZ,delay;
        readonly Opponent nearBrain=new Opponent();
        int nearLevel=-1,nearStyle;
        bool judged,leave;

        public Singles(bool aServes=true,int seed=47)
        {
            Film=new RallyFilm();Score=new Match(aServes);
            Away.Guided=false;
            preparation=new Random(seed^0x3471);rand=new Random(seed);execution=new Random(seed^0x51ae19);
            Prepare();
        }
        static void Place(Practice p,bool serving,int sign)
        {
            p.NewBall();p.AttackRun=0;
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
            TrackStroke(striker,path);
            receiver.NewBall();
            striker.Path=path;receiver.Path=path.Opposite();
            striker.Phase=Stage.Returning;receiver.Phase=Stage.Incoming;
            receiver.Landing=receiver.Path.Last.P;
            striker.Time=receiver.Time=0;striker.Armed=receiver.Armed=null;
            judged=leave=false;delay=.27+rand.NextDouble()*.12+(1-(!a && nearLevel>=0?nearLevel:Level))*.073;
            Film.Record(this,true);
            // A deep or wide recovery costs time. The computer must brake after its swing.
            if(nearLevel>=0 && (a || Service)){nearX=Home.X*.33;nearZ=-3.65;}
            if(!a || Service){wantX=Away.X*.33;wantZ=-3.65;}
        }

        // Observe a launched shuttle only after the reaction delay. No player aim or queued strokes.
        void Track(Practice self,Practice other,Opponent brain,int tier,ref double wantX,ref double wantZ)
        {
            int style=self==Home?nearStyle:AwayStyle;
            if(self.Phase==Stage.Returning && self.Swing>(style==Speed||style==NetPlay?.17:.28)){
                wantX=brain.SideBias*(.22+.26*tier);
                wantZ=brain.ReadDepth(other.Visible,tier);
                if(self.AttackRun>0 && self.Energy>24){
                    wantZ+=style==Attack?.95:.23;
                    if(self.AttackRun>=2)wantZ+=.18;
                }
                if(style==NetPlay && self.Stroke==Shot.Drop)wantZ+=1.15;
                if(style==Counter)wantZ-=.56;
                if(style==Speed)wantZ+=.49;
            }
            if(self.Phase==Stage.Incoming && !judged && Timer>=delay){
                judged=true;
                showAttack=preparation.NextDouble()<(style==Disguise?.98:style==Attack?.72:.23);
                Sample s=self.Ball;
                var forecast=Flight.Launch(s.P,s.V);
                var estimate=forecast.Last.P;
                double margin=(4-tier)*.012;
                leave=Math.Abs(estimate.X)>Flight.HalfWidth+margin || estimate.Z< -Flight.End-margin || forecast.Result==Verdict.Net;
                if(!Service && !leave && estimate.Z<0){
                    brain.Resolve(other.Deceived,self.VZ,wantZ,estimate.Z);
                    baited|=brain.Fooled;
                    brain.Observe(estimate,estimate.Z> -3?Shot.Drop:Shot.Clear);
                }
                wantX=estimate.X+(rand.NextDouble()-.5)*(.52-.08*tier);
                wantZ=estimate.Z-.08;
                // Meet the shuttle at a reachable height instead of chasing its shadow.
                if((tier>=2 || style==Speed) && !leave){
                    for(double t=.03;t<forecast.Last.Time;t+=.025){
                        var intercept=forecast.At(t).P;
                        if(intercept.Z>-.15 || intercept.Y>2.52 || intercept.Y<.5)continue;
                        double rx=intercept.X-self.X,rz=intercept.Z-.32-self.Z;
                        if(Math.Sqrt(rx*rx+rz*rz)>t*(tier==4?5.65:4.55)+.55)continue;
                        wantX=intercept.X;wantZ=intercept.Z-.32;
                        break;
                    }
                }
            }
            if(self.Phase==Stage.Incoming && judged && showAttack && !leave && self.Ball.P.Z<0 && self.Ball.P.Y>2.55 && (tier>=2 || style==Disguise))
                self.Visible=Shot.Smash;
            double dx=wantX-self.X,dz=wantZ-self.Z;
            double dist=Math.Sqrt(dx*dx+dz*dz);
            double gain=Math.Max(tier>=3?.48:.93,dist);
            double pace=self.Phase==Stage.Returning && self.Swing<.33?.3:.81;
            pace=Math.Min(1,pace*(1+(tier-1)*.13));
            bool rush=tier>=2 && dist>(tier==4?.85:tier==3?1.35:1.95) && self.Energy>18 &&
                (self.Phase==Stage.Incoming && judged || tier==4 && self.Swing>.32);
            self.Move(pace*dx/gain,pace*dz/gain,rush);
        }

        void Reply(Practice self,Practice other,int tier,int style)
        {
            var hit=self.Ball.P;
            // Use local court coordinates. A positive home X is on the computer's left.
            double direction=Math.Abs(other.X)>.75?Math.Sign(other.X):(rand.Next(2)==0?-1:1);
            double depth=-other.Z;
            double roll=rand.NextDouble();
            Shot choice=Shot.Clear;
            double z=5.15+rand.NextDouble()*.98;
            bool pressure=Math.Max(Score.A,Score.B)>=13;
            int level=tier;
            if(level>=3 && Math.Abs(other.VX)>2.5 && other.VX*other.X<0 && rand.NextDouble()<.55)
                direction=-Math.Sign(other.X);
            double x=direction*Math.Min(2.44,.78+.34*level+rand.NextDouble()*.91);
            // Attack high returns immediately. Vary the line, including attacks at the moving player's body.
            double aggression=.15+.18*level;
            bool stretched=Math.Abs(other.X)>1.45 || other.Energy<35;
            switch(style){
                case Attack: aggression+=.29;break;
                case RallyControl: aggression-=.31;break;
                case Counter: aggression+=stretched?.28:-.27;break;
                case NetPlay: aggression-=.24;break;
                case Speed: aggression+=hit.Z>-3.8?.30:-.16;break;
                case Disguise: aggression-=.16;break;
            }
            // Follow a weak reply, but recover on a low or stretched contact.
            if(self.AttackRun>0 && self.Energy>30 && hit.Y>1.65 && hit.Z>-4.4){
                aggression+=style==Attack?.18:.10;
                if(Math.Abs(other.VX)>2.4)direction=-Math.Sign(other.VX);
            }
            if(level>=3 && (pressure||other.Energy<38))aggression+=.09;
            // Only inside the short service line. Preserve every decision behind it.
            if(hit.Z>-1.98)aggression*=.88;
            bool overhead=hit.Y>=2.12;
            bool drive=level>=1 && hit.Y>=1.52-.09*level && !overhead && hit.Z>-3.8;
            // Follow an exposed corner with a change of depth. Keep a safety
            // margin for low, stretched contacts and never inspect a queued input.
            if(style==Speed && hit.Y>=1.95 && hit.Z<=-1.8 && depth<4.6 && rand.NextDouble()<.42){
                self.Request(Shot.Clear,direction*2.32,6.38);return;
            }
            if(style==RallyControl && depth>=3.85 && hit.Y>1.2 && rand.NextDouble()<.57){
                self.Request(Shot.Drop,direction*2.24,1.24);return;
            }
            if(style==NetPlay && depth>3.2 && hit.Y>1.05 && rand.NextDouble()<.54){
                self.Request(Shot.Drop,direction*1.84,.95);return;
            }
            if(other.AttackRun>0 && hit.Y<1.6 && depth>3.4 && roll<(style==Counter?.9:.28)){
                self.Request(Shot.Drop,direction*1.75,1.58);return;
            }
            if(style==NetPlay && hit.Z>-2.55 && hit.Y>.65 && depth>1.75 && roll<.78){
                self.Request(Shot.Drop,direction*1.87,.78+.6*rand.NextDouble());return;
            }
            if(style==Counter && !stretched && hit.Y<1.65 && roll<.72){
                if(depth>3.8)self.Request(Shot.Drop,direction*1.52,1.34);
                else self.Request(Shot.Clear,direction*.82,6.37);
                return;
            }
            if(style==RallyControl && depth<3.85 && rand.NextDouble()<.72){
                self.Request(Shot.Clear,direction*(hit.Y<1.3?1.05:2.12),6.32);return;
            }
            if(style==Disguise && overhead && self.Visible==Shot.Smash && roll>.48){
                self.Request(Shot.Drop,direction*2.04,1.25);return;
            }
            if(self.Energy>24-5*level && (overhead || drive) && roll<aggression*(drive?.59+.08*level:1)){
                double lane=rand.NextDouble();
                if(style==Attack && lane<.44)lane=.05;
                double target=x;
                if(level>=1 && lane<.16)target=Math.Max(-2.2,Math.Min(2.2,-other.X-.12*other.VX));
                else if(level>=2 && lane<.37)target=hit.X<0?-2.1:2.1;
                if(level>=3 && lane>.72)target=direction*2.41;
                double length=Math.Min(6.36,3.32-.4*hit.Z+rand.NextDouble()*1.35);
                var path=Flight.StrokePath(hit,Shot.Smash,target,length,false,36*self.Explosive,null);
                if(path.Result==Verdict.In && path.Clearance>.045){
                    self.Request(Shot.Smash,target,length);
                    return;
                }
            }
            // Push past a forward opponent. When pressed, buy recovery time with a central clear.
            if(hit.Y>=1.95 && hit.Z<=-1.8 && depth<(style==Speed?4.6:3.45) && self.Energy>24 &&
                rand.NextDouble()<(style==Speed?.55+.095*level:.38+.115*level)){
                self.Request(Shot.Clear,direction*(1.76+.12*level),5.88+.11*level);
                return;
            }
            if(hit.Y<1.15 && (self.Energy<30 || Math.Abs(self.X)>1.85) && roll>.3){
                self.Request(Shot.Clear,direction*.85,6.1);return;
            }
            double dropChance=(depth>4.3?.38:.12)+.08*level;
            if(style==NetPlay || (style==RallyControl && depth>=3.85))dropChance+=.32;
            if((self.Energy>24 || level>=2) && hit.Y>1.1 && rand.NextDouble()<dropChance){
                choice=Shot.Drop;
                z=1.36-.16*level+rand.NextDouble()*.85;
                if(level>=2 && hit.Z>-2.2 && Math.Abs(hit.X)>.65)x=-Math.Sign(hit.X)*2.12;
            }
            if(level>=3 && hit.Y<=1.1 && hit.Z>-2.7 && depth>2.4 && roll<.72){
                choice=Shot.Drop;z=.82+.52*roll;x=direction*2.36;
            }
            if(choice==Shot.Clear){
                if(level>=2)z=6.12+rand.NextDouble()*.39;
                if(depth>4.45 || self.Energy<25)x=direction*Math.Min(1.12,Math.Abs(x));
            }
            self.Request(choice,x,z);
        }

        internal Flight BotReturn(Practice player,int tier){
            int control=nearLevel<0 && ErrorTier>=0?ErrorTier:tier;
            if(control<4 && execution.NextDouble()<Opponent.ErrorRate(control,player)){
                // Miss the intended line before launch. The receiver can still play the shuttle.
                double excess=.04+.22*execution.NextDouble();
                if(player.AimZ>=5.4 && execution.NextDouble()<.65)player.AimZ=Flight.End+excess;
                else player.AimX=(player.AimX<0?-1:1)*(Flight.HalfWidth+excess);
                return Flight.Guided(player.Contact,player.Stroke,player.AimX,player.AimZ);
            }
            Flight path=player.ReturnFlight();
            if(path.Result==Verdict.In && path.Clearance>=.025)return path;
            return Flight.Guided(player.Contact,player.Stroke,player.AimX,player.AimZ);
        }

        public void SkipBreak(){
            if(BreakSeconds>0 && Timer>=BreakIntro)Timer=Math.Max(Timer,BreakIntro+BreakSeconds-.36);
        }

        public void Continue()
        {
            if(Home.Height>0 || Away.Height>0)return;
            if(State==RallyState.BetweenGames){Score.NextGame();GameStats=new MatchStats();}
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
            GameStats.Close(this,path,underPressure);AllStats.Close(this,path,underPressure);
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

        // Both AIs see the same flight information and keep separate movement targets.
        public void SpectateStep(int level,int style){
            nearLevel=level;nearStyle=style;Home.Guided=false;
            Step(0,0,false);
        }
        public void Step(double x,double z,bool sprint)
        {
            Timer+=Practice.Tick;
            if(State==RallyState.Serve){
                if(!Friends && (!Score.AServes || nearLevel>=0) && Timer>=1.45)StartServe(rand.NextDouble()<.54);
                return;
            }
            if(State!=RallyState.Play){
                // Score is locked. Both players still need to land and finish their swings.
                Home.Move(0,0,false);Away.Move(0,0,false);
                if((State==RallyState.Point && Timer>=1.55) ||
                    (BreakSeconds>0 && Remaining==0))Continue();
                return;
            }
            double ax=Home.X,az=Home.Z,bx=Away.X,bz=Away.Z;
            if(nearLevel>=0)Track(Home,Away,nearBrain,nearLevel,ref nearX,ref nearZ);
            else Home.Move(x,z,sprint);
            if(Friends)Away.Move(RemoteX,RemoteZ,RemoteSprint);else Track(Away,Home,Brain,Level,ref wantX,ref wantZ);
            double da=Travel(Home,ax,az),db=Travel(Away,bx,bz);
            GameStats.A.Metres+=da;AllStats.A.Metres+=da;
            GameStats.B.Metres+=db;AllStats.B.Metres+=db;
            Film.Record(this,false);
            var hitter=LastA?Home:Away;
            if(Timer>=hitter.Path.Last.Time){FinishPoint(hitter.Path);return;}
            var next=LastA?Away:Home;
            int botLevel=next==Home?nearLevel:Friends?-1:Level;
            if(botLevel>=0 && judged && !leave && next.Reached)Reply(next,hitter,botLevel,next==Home?nearStyle:AwayStyle);
            if(!next.TryContact())return;
            Flight path=botLevel>=0?BotReturn(next,botLevel):next.ReturnFlight();
            StartFlight(next==Home,path);
        }
    }
}
