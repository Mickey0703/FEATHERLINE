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
            public bool won,wrong;
            public string reason;
            public Drill drill;
        }
        readonly System.Collections.Generic.List<Point> points=new System.Collections.Generic.List<Point>();
        readonly System.Collections.Generic.List<Frame> tape=new System.Collections.Generic.List<Frame>();
        Frame[] last=new Frame[0];
        int ticks;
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
        public Frame At(double seconds){
            if(Count==0)throw new InvalidOperationException("No completed point");
            int low=0,high=Count-1;
            while(low<high){
                int mid=(low+high+1)/2;
                if(last[mid].Time<=last[0].Time+seconds)low=mid;
                else high=mid-1;
            }
            return last[low];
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
            points.Add(new Point{frames=last,game=game.Number,a=game.Score.A,b=game.Score.B,level=level,
                shots=game.Rally,won=game.WonA,wrong=wrong,reason=Explanation,drill=drill});
            Selected=Total-1;
        }
    }
}
