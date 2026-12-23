using System;

namespace FeatherLine
{
    public enum WeekAction { Test, Match, Train, Rest }

    [Serializable]
    public sealed class CampusSeason
    {
        public const int Weeks=10;
        public static readonly string[] Names={"","LU","HAN","LIN","HE"};
        public static readonly string[] Schools={"西安云川大学","成都青岚大学","武汉长汀大学","南京松庭大学","队内"};
        public static readonly string[] Calendar={"校队落点测试","队内选拔","备战周","高校联赛第一轮","调整周",
            "高校联赛第二轮","备战周","高校联赛第三轮","西安地区公开赛","职业选拔赛"};
        public int version=1,week=1,seed,cash=300,fatigue,potential,skill,sponsor,talent;
        public string athlete,card;
        public bool starter,qualified,pro,injuries,aging,retirement,injured;
        public int[] points=new int[4],form=new int[4],wins=new int[5],losses=new int[5];
        public string[] reports=new string[Weeks];
        public int[] balance=new int[Weeks];
        public bool Done { get{return week>Weeks;} }
        public bool League { get{return week==4||week==6||week==8;} }
        public bool Trial { get{return week==2||(!starter && week>=3 && week<=8);} }
        public bool CanPlay { get{return !injured && (Trial||League||week==9||week==10&&qualified);} }
        public int Rival { get{return Trial?4:League?week/2-1:week==9?1:3;} }
        public int Prize { get{return Trial?0:League?150:week==9?300:500;} }
        public int Fee { get{return week==9?80:0;} }
        public int Grant { get{return sponsor==1?40:0;} }
        public int Gain { get{return Math.Min(15+talent*3-potential,3+talent);} }
        public int Rank(int i){
            int rank=1;
            for(int j=0;j<4;j++)if(points[j]>points[i])rank++;
            return rank;
        }
        public static CampusSeason Create(string json,int seed,bool injuries,bool aging,bool retirement){
            return new CampusSeason{athlete=Guid.NewGuid().ToString("N"),card=json,seed=seed,talent=seed%3,
                injuries=injuries,aging=aging,retirement=retirement};
        }
        public bool Valid(){
            return version==1 && !string.IsNullOrEmpty(athlete) && week>=1 && week<=Weeks+1 && seed>=0 &&
                cash>=0 && fatigue>=0 && fatigue<=100 && sponsor>=0 && sponsor<=2 && talent==seed%3 &&
                points!=null && points.Length==4 && form!=null && form.Length==4 &&
                wins!=null && wins.Length==5 && losses!=null && losses.Length==5 &&
                reports!=null && reports.Length==Weeks && balance!=null && balance.Length==Weeks;
        }
        public bool Sign(int deal){
            if(sponsor!=0 || week<3 || week>5 || deal<1 || deal>2)return false;
            sponsor=deal;return true;
        }
        public bool Allowed(WeekAction action){
            if(Done)return false;
            if(week==1)return action==WeekAction.Test;
            if(action==WeekAction.Match)return CanPlay && cash>=Fee;
            if(action==WeekAction.Train)return !injured && cash>=50 && Gain>0;
            return action==WeekAction.Rest;
        }
        // One immutable fixture per athlete and week. Result callbacks carry the original week.
        public bool Finish(int expectedWeek,WeekAction action,int a,int b){
            if(expectedWeek!=week || !Allowed(action))return false;
            int before=cash;
            string news;
            bool played=action==WeekAction.Match;
            bool win=played && a==2;
            if(played){
                if(Math.Max(a,b)!=2 || Math.Min(a,b)<0 || a==b)return false;
                int rival=Rival;
                (win?wins:losses)[rival]++;
                cash-=Fee;
                if(win)cash+=Prize+(sponsor==2?140:0);
                skill=Math.Min(potential,skill+(win?3:1));
                fatigue+=24;
                news=(Trial?(week==2?"队内选拔":"主力复选"):Calendar[week-1])+"   "+a+" : "+b+"   "+Names[rival];
                if(Trial){
                    starter=win;
                    news+=win?"   入选主力":"   替补";
                }else if(week==9)qualified=win;
                else if(week==10)pro=win;
            }else if(action==WeekAction.Test){
                if(a<0 || a>10)return false;
                potential=2+a;
                news="落点测试   "+a+" / 10   潜力 +"+potential;
            }else if(action==WeekAction.Train){
                int gain=Gain;
                cash-=50;potential+=gain;fatigue+=30;
                news="专项训练   潜力 +"+gain;
            }else{
                fatigue=Math.Max(0,fatigue-45);
                news=injured?"康复休息":"休息";
            }
            cash+=Grant;
            var random=new Random(unchecked(seed+week*7919));
            injured=injuries && fatigue>=85 && action!=WeekAction.Rest && random.Next(100)<35;
            fatigue=Math.Min(100,fatigue);
            if(League){
                int other=week/2-1;
                if(played && !Trial)points[win?0:other]+=3;
                else {points[other]+=3;news+="   缺赛";}
                int j=other%3+1,k=j%3+1;
                int edge=(j+1)%3==k%3?2:-2;
                int winner=Strength(j)+random.Next(9)+edge>=Strength(k)+random.Next(9)?j:k;
                points[winner]+=3;
                news+="   /   "+Names[winner]+" 胜 "+Names[winner==j?k:j];
            }
            for(int i=1;i<=3;i++)form[i]=random.Next(-2,3);
            reports[week-1]=news;balance[week-1]=cash-before;
            week++;
            return true;
        }
        public int Strength(int i){return i==4?0:i+form[i];}
    }
}
