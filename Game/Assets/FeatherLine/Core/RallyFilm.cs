using System;

namespace FeatherLine
{
    public sealed class RallyFilm
    {
        public struct Frame
        {
            public Practice A,B;
            public double Time;
            public int Rally;
        }
        public sealed class Point {
            internal Frame[] frames;
            public int game,a,b,level,shots;
            public bool won,wrong,highlight;
            public int peak;
            public Finish finish;
            public bool hitterA;
            public V3 landing;
            public string reason;
            public Drill drill;
        }
        readonly System.Collections.Generic.List<Point> points=new System.Collections.Generic.List<Point>();
        readonly System.Collections.Generic.List<Frame> tape=new System.Collections.Generic.List<Frame>();
        Frame[] last=new Frame[0];
        int ticks;
        public Point Get(int i){return points[i];}
        public readonly double[,] PositionTime=new double[2,20];
        void AddTime(int side,Practice p,double seconds){
            int column=Math.Max(0,Math.Min(3,(int)((p.X/5.18+.5)*4)));
            int row=Math.Max(0,Math.Min(4,(int)(-p.Z/6.7*5)));
            PositionTime[side,row*4+column]+=seconds;
        }
        public int Selected {get;private set;}
        public int Total {get{return points.Count;}}
        public Point Current {get{return points[Selected];}}
        public int Samples(Drill drill){return points.FindAll(p=>!p.won && p.drill==drill).Count;}
        public int Suggest(){
            int best=-1,highest=0;
            foreach(Drill drill in new[]{Drill.Corners,Drill.Short,Drill.Deep,Drill.Sideline,Drill.Alternate}){
                int count=Samples(drill);
                if(count<=highest)continue;
                highest=count;best=points.FindLastIndex(p=>!p.won && p.drill==drill);
            }
            return best<0?Total-1:best;
        }
        public void Select(int index){
            if(index<0 || index>=Total)throw new ArgumentOutOfRangeException("index");
            Selected=index;last=Current.frames;Explanation=Current.reason;
            PlayedLevel=Current.level;Misread=Current.wrong;
        }
        public int NextExample(int direction){
            int j=Selected;
            for(int i=0;i<Total;i++){
                j=(j+Total+direction)%Total;
                if(!points[j].won && points[j].drill==Current.drill)return j;
            }
            return Selected;
        }
        public int Highlight(int start,int direction){
            for(int i=1;i<=Total;i++){
                int j=(start+i*direction+Total)%Total;
                if(points[j].highlight)return j;
            }
            return -1;
        }
        public int Count {get{return last.Length;}}
        public double Duration {get{return Count==0?0:last[Count-1].Time-last[0].Time;}}
        public string Explanation {get;private set;}
        public int PlayedLevel {get;private set;}
        public bool Misread {get;private set;}
        public void Begin(){tape.Clear();ticks=0;}
        public void Record(Singles game,bool strike){
            if(!strike && ++ticks%4!=0)return;
            tape.Add(new Frame{A=game.Home.Snapshot(),B=game.Away.Snapshot(),
                Time=ticks*Practice.Tick,Rally=game.Rally});
        }
        public Frame At(double seconds){return last[IndexAt(seconds)];}
        int IndexAt(double seconds){
            if(Count==0)throw new InvalidOperationException("No completed point");
            int low=0,high=Count-1;
            while(low<high){
                int mid=(low+high+1)/2;
                if(last[mid].Time<=last[0].Time+seconds)low=mid;
                else high=mid-1;
            }
            return low;
        }
        public Frame PoseAt(double seconds){
            int i=IndexAt(seconds);
            var frame=last[i];
            frame.A=frame.A.Snapshot();frame.B=frame.B.Snapshot();
            if(i+1<Count){
                var next=last[i+1];
                double u=Math.Max(0,Math.Min(1,(seconds+last[0].Time-frame.Time)/Math.Max(.000001,next.Time-frame.Time)));
                Blend(frame.A,next.A,u);Blend(frame.B,next.B,u);
            }
            return frame;
        }
        static void Blend(Practice p,Practice q,double u){
            p.X+=u*(q.X-p.X);p.Z+=u*(q.Z-p.Z);p.Height+=u*(q.Height-p.Height);
            p.VX+=u*(q.VX-p.VX);p.VZ+=u*(q.VZ-p.VZ);p.Stride+=u*(q.Stride-p.Stride);
            if(p.Path==q.Path){p.Time+=u*(q.Time-p.Time);p.Swing+=u*(q.Swing-p.Swing);}
        }
        // Sample the solved flight between stored poses without modifying the recording.
        public Sample ShuttleAt(double seconds){
            var frame=At(seconds);
            double offset=Math.Max(0,last[0].Time+seconds-frame.Time);
            return frame.A.Path.At(frame.A.Time+offset);
        }
        // A guest receives samples at network cadence, including a fresh path at every hit.
        double remoteStart,remoteTime;
        int remoteRally;
        public void RemoteSample(Singles game,bool ended){
            if(game.Home.Path==null)return;
            if(tape.Count==0 || (game.Rally==1 && remoteRally!=1)){
                Begin();remoteStart=remoteTime=0;remoteRally=0;
            }
            if(game.Rally!=remoteRally){remoteStart=remoteTime;remoteRally=game.Rally;}
            remoteTime=remoteStart+(ended?game.Home.Path.Last.Time:game.Home.Time);
            ticks=(int)Math.Round(remoteTime/Practice.Tick);
            if(ended){
                Complete(game,game.Reason,0,false);
                Current.a-=game.WonA?1:0;Current.b-=game.WonA?0:1;
                tape.Clear();remoteRally=0;
            }else Record(game,true);
        }
        public void Complete(Singles game,Finish reason,int level,bool wrong){
            Record(game,true);
            last=tape.ToArray();
            PlayedLevel=level;Misread=wrong;
            var attacker=game.LastA?game.Home:game.Away;
            var defender=game.LastA?game.Away:game.Home;
            var path=attacker.Path;
            double wide=Math.Abs(path.Last.P.X)-Flight.HalfWidth;
            double deep=path.Last.P.Z-Flight.End;
            string who=game.LastA?"玩家":"电脑";
            if(reason==Finish.Net) Explanation=who+"下网，触网点低于网带 "+(-path.Clearance*100).ToString("F0")+" 厘米";
            else if(reason==Finish.Out){
                double mm=Math.Max(wide,deep)*1000;
                string distance=mm<.5?"不足 1":mm.ToString("F0");
                Explanation=who+"回球超出"+(wide>deep?"边线":"底线")+" "+distance+" 毫米";
            }else if(reason==Finish.ServiceFault)Explanation=who+"发球没有落入对角发球区";
            else if(game.LastA)Explanation=wrong?"电脑预判失误，反向移动后未能救回":"对方未能接回你的球";
            else if(!defender.HadWindow)Explanation=defender.Shortfall>.05 && defender.Shortfall<20?
                "未到位，最近仍差 "+defender.Shortfall.ToString("F2")+" 米":"来球已越过身体，请提前移动";
            else if(!defender.Commanded)Explanation="球已进入可击范围，但没有收到击球指令";
            else if(defender.Expired)Explanation="引拍已超时，提前准备时请按住击球键";
            else Explanation="错过触球窗口，请稍早按下击球键";
            Drill drill=game.WonA?Drill.Alternate:game.LastA?
                (reason==Finish.Net?Drill.Short:reason==Finish.Out?(deep>=wide?Drill.Deep:path.Last.P.Z<=1.98?Drill.Short:Drill.Sideline):Drill.Alternate):
                !defender.HadWindow?Drill.Corners:Drill.Alternate;
            int peak=0;
            bool chain=false,skill=false;
            int seen=0;
            foreach(var frame in last){
                if(frame.Rally==seen)continue;
                seen=frame.Rally;
                var hit=frame.A.Phase==Stage.Returning?frame.A:frame.B;
                peak=Math.Max(peak,Singles.SmashSpeed(hit,hit.Path,seen==1));
                chain|=hit.AttackRun>=2;
                skill|=hit.Style==Variant.Spin || hit.Style==Variant.Cross || hit.Style==Variant.Block;
            }
            for(int i=1;i<last.Length;i++){
                double dt=Math.Max(0,last[i].Time-last[i-1].Time);
                AddTime(0,last[i-1].A,dt);AddTime(1,last[i-1].B,dt);
            }
            bool missedEasy=defender.HadWindow && !defender.Commanded && defender.Energy>25 &&
                attacker.Stroke!=Shot.Smash && !wrong;
            bool highlight=!missedEasy && reason==Finish.Winner && game.Rally>=3 &&
                (game.Rally>=9 || chain || (skill && game.Rally>=5) || (peak>=165 && game.Rally>=4) || wrong);
            points.Add(new Point{frames=last,finish=reason,hitterA=game.LastA,landing=path.Last.P,peak=peak,highlight=highlight,game=game.Number,a=game.Score.A,b=game.Score.B,level=level,
                shots=game.Rally,won=game.WonA,wrong=wrong,reason=Explanation,drill=drill});
            Selected=Total-1;
        }
    }
}
