using System;

namespace FeatherLine
{
    // The match number is monotonic across years. Each draw is a seven-match
    // elimination tree: quarterfinals 0..3, semifinals 4..5, final 6.
    [Serializable]
    public sealed class WorldTour
    {
        public static readonly string[] Stops={"吉隆坡公开赛","新加坡大师赛","东京公开赛","哥本哈根大师赛","巴黎世界冠军赛","上海年终总决赛"};
        public static readonly string[] Countries={"CHN","JPN","DEN","MAS","FRA","IND","KOR","INA"};
        public static readonly string[] Styles={"均衡","强攻","拉吊","防反","网前","突击","假动作"};
        public static int Style(int player){return player%Styles.Length;}
        public string[] names={"WU","ITO","BO","TAN","LEO","RAJ","KIM","ADI"};
        public int[] form=new int[8],points={0,230,430,120,300,160,500,200},wins=new int[8],losses=new int[8],titles=new int[8];
        public int[] strength={2,2,3,1,2,1,3,2},draw=new int[15],scores=new int[7];
        public int version=1,seed,serial,cash,skill;
        public string card,athlete;
        public string[] news=new string[8];
        public string[] champions=new string[0],leaders=new string[0];
        public int Year {get{return 2028+serial/42;}}
        public int Stop {get{return serial/7%6;}}
        public int MatchIndex {get{return serial%7;}}
        public int A {get{return draw[2*MatchIndex];}}
        public int B {get{return draw[2*MatchIndex+1];}}
        public bool PlayerMatch {get{return A==0 || B==0;}}
        public int Near {get{return B==0?0:A;}}
        public int Far {get{return B==0?A:B;}}
        public int MatchSeed {get{return unchecked(seed+serial*7919);}}
        public int Weight {get{return Stop>=4?3:Stop%2+1;}}
        public int Award {get{return Weight*(MatchIndex<4?100:MatchIndex<6?200:400);}}
        public static string Round(int i){return i<4?"八强赛":i<6?"半决赛":"决赛";}
        public static WorldTour Start(string tag,string card,int seed,CampusSeason school){
            var t=new WorldTour{card=card,seed=seed,athlete=Guid.NewGuid().ToString("N")};
            t.names[0]=tag;
            if(school!=null && school.pro && school.Done){
                t.cash=school.cash;t.skill=school.skill;t.athlete=school.athlete;
            }
            t.MakeDraw();return t;
        }
        public bool Valid(){
            if(version!=1 || serial<0 || cash<0 || string.IsNullOrEmpty(athlete) ||
                names==null || names.Length!=8 || draw==null || draw.Length!=15 || scores==null || scores.Length!=7 ||
                champions==null || champions.Length!=serial/7 || leaders==null || leaders.Length!=serial/42 ||
                news==null || news.Length!=8)return false;
            foreach(int[] list in new[]{form,points,wins,losses,titles,strength})if(list==null || list.Length!=8)return false;
            int mask=0;
            for(int i=0;i<8;i++){
                if(string.IsNullOrEmpty(names[i]) || draw[i]<0 || draw[i]>=8)return false;
                mask|=1<<draw[i];
            }
            for(int i=0;i<7;i++){
                if(i>=MatchIndex){if(draw[8+i]!=-1 || scores[i]!=0)return false;continue;}
                int a=scores[i]/10,b=scores[i]%10;
                if(!ScoreOk(a,b) || draw[8+i]!=draw[2*i+(a>b?0:1)])return false;
            }
            return mask==255;
        }
        public int[] Order(){
            int[] order={0,1,2,3,4,5,6,7};
            Array.Sort(order,delegate(int a,int b){
                int cmp=points[b].CompareTo(points[a]);
                if(cmp==0)cmp=titles[b].CompareTo(titles[a]);
                return cmp!=0?cmp:a.CompareTo(b);
            });
            return order;
        }
        void MakeDraw(){
            var order=Order();var rng=new Random(MatchSeed);
            for(int i=7;i>4;i--){int j=rng.Next(4,i+1),tmp=order[i];order[i]=order[j];order[j]=tmp;}
            int[] slots={0,7,3,4,2,5,1,6};
            for(int i=0;i<8;i++)draw[i]=order[slots[i]];
            // Mirror the opening bracket so the new entrant always plays first.
            if(serial==0){
                int offset=Array.IndexOf(draw,0)&6;
                for(int i=0;i<8;i++)draw[i]=order[slots[i^offset]];
            }
            for(int i=0;i<7;i++){draw[i+8]=-1;scores[i]=0;}
        }
        public int Level(int i,int rival){
            int edge=((i-rival+9)%3==1?1:0);
            return Math.Max(0,Math.Min(4,strength[i]+form[i]+edge));
        }
        static bool ScoreOk(int a,int b){return Math.Max(a,b)==2 && Math.Min(a,b)>=0 && a!=b;}
        public bool Settle(int expected,int home,int away){
            if(expected!=serial || !ScoreOk(home,away))return false;
            int a=Near==A?home:away,b=Near==A?away:home;
            int winner=a>b?A:B,loser=a>b?B:A,m=MatchIndex;
            draw[m+8]=winner;scores[m]=10*a+b;
            bool upset=points[loser]-points[winner]>=300;
            points[winner]+=Award;
            if(PlayerMatch){
                if(winner==0){wins[loser]++;cash+=Award*5;}else losses[winner]++;
            }
            var rng=new Random(MatchSeed);
            form[winner]=Math.Min(1,form[winner]+rng.Next(2));form[loser]=Math.Max(-1,form[loser]-rng.Next(2));
            string result=names[winner]+"  2 : "+Math.Min(a,b)+(upset?"  爆冷击败 ":"  击败 ")+names[loser];
            if(m==6){
                titles[winner]++;
                Array.Resize(ref champions,champions.Length+1);champions[champions.Length-1]=names[winner];
                result+=titles[winner]==1?"  首次夺冠":"  夺冠";
            }
            Array.Copy(news,0,news,1,news.Length-1);
            news[0]=Year+"  "+Stops[Stop]+"  "+Round(m)+"    "+result;
            serial++;
            if(serial%42==0){
                Array.Resize(ref leaders,leaders.Length+1);leaders[leaders.Length-1]=names[Order()[0]];
                for(int i=0;i<8;i++)points[i]/=2;
                for(int i=1;i<8;i++)strength[i]=Math.Max(1,Math.Min(3,strength[i]+rng.Next(-1,2)));
            }
            if(m==6){
                for(int i=1;i<8;i++)form[i]=rng.Next(-1,2);
                MakeDraw();
            }
            return true;
        }
        public bool Simulate(int expected){
            if(expected!=serial)return false;
            int a=0,b=0;var rng=new Random(MatchSeed);
            while(a<2 && b<2){
                if(rng.Next(100)<50+8*(Level(Near,Far)-Level(Far,Near)))a++;else b++;
            }
            return Settle(expected,a,b);
        }
    }
}
