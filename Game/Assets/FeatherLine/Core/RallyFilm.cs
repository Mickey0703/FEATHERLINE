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
        const int Capacity=300;
        readonly Frame[] tape=new Frame[Capacity];
        Frame[] last=new Frame[0];
        int index,stored,ticks;
        public int Count {get{return last.Length;}}
        public double Duration {get{return Count==0?0:last[Count-1].Time-last[0].Time;}}
        public string Explanation {get;private set;}
        public int PlayedLevel {get;private set;}
        public bool Misread {get;private set;}
        public void Begin(){stored=index=ticks=0;}
        public void Record(Singles game,bool strike){
            if(!strike && ++ticks%4!=0)return;
            tape[index]=new Frame{A=game.Home.Snapshot(),B=game.Away.Snapshot(),
                Time=ticks*Practice.Tick,Rally=game.Rally};
            index=(index+1)%Capacity;
            stored=Math.Min(stored+1,Capacity);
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
            last=new Frame[stored];
            for(int i=0;i<stored;i++)last[i]=tape[(index+Capacity-stored+i)%Capacity];
            PlayedLevel=level;Misread=wrong;
            var attacker=game.LastA?game.Home:game.Away;
            var defender=game.LastA?game.Away:game.Home;
            var path=attacker.Path;
            string who=game.LastA?"玩家":"电脑";
            if(reason==Finish.Net) Explanation=who+"下网，触网点低于网带 "+(-path.Clearance*100).ToString("F0")+" 厘米";
            else if(reason==Finish.Out){
                double excess=Math.Max(Math.Abs(path.Last.P.X)-Flight.HalfWidth,path.Last.P.Z-Flight.End);
                Explanation=who+"出界，超出边线或底线 "+Math.Max(0,excess*100).ToString("F0")+" 厘米";
            }else if(reason==Finish.ServiceFault)Explanation=who+"发球没有落入对角发球区";
            else if(game.LastA)Explanation=wrong?"电脑预判失误，反向移动后未能救回":"对方未能接回你的球";
            else if(!defender.HadWindow)Explanation=defender.Shortfall>.05 && defender.Shortfall<20?
                "未到位，最近仍差 "+defender.Shortfall.ToString("F2")+" 米":"来球已越过身体，请提前移动";
            else if(!defender.Commanded)Explanation="球已进入可击范围，但没有收到击球指令";
            else if(defender.Expired)Explanation="引拍已超时，提前准备时请按住击球键";
            else Explanation="错过触球窗口，请稍早按下击球键";
        }
    }
}
