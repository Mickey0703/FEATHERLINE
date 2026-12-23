using System;

namespace FeatherLine
{
    public sealed class Match
    {
        public int A {get;private set;}
        public int B {get;private set;}
        public int GamesA {get;private set;}
        public int GamesB {get;private set;}
        public bool AServes {get;private set;}
        public bool Swapped {get;private set;}
        public bool Interval {get;private set;}
        public bool Finished {get{return GamesA==2 || GamesB==2;}}
        public bool ServeRight {get{return (AServes?A:B)%2==0;}}
        public bool GameOver {get{return Math.Max(A,B)==21 || (Math.Max(A,B)>=15 && Math.Abs(A-B)>=2);}}

        public int ChancesA {get;private set;}
        public int ChancesB {get;private set;}
        public int TotalChancesA {get;private set;}
        public int TotalChancesB {get;private set;}
        public string Conversion(bool home,bool wholeMatch){
            int won=wholeMatch?(home?GamesA:GamesB):GameOver && (A>B)==home?1:0;
            int played=wholeMatch?(home?TotalChancesA:TotalChancesB):(home?ChancesA:ChancesB);
            return won+" / "+played;
        }
        internal void RestoreChances(int a,int b,int totalA,int totalB){
            ChancesA=a;ChancesB=b;TotalChancesA=totalA;TotalChancesB=totalB;
        }
        void CountPlayedPoint(){
            // Only the rally actually contested counts. At 20-all both can close.
            if(CanClose(true)){ChancesA++;TotalChancesA++;}
            if(CanClose(false)){ChancesB++;TotalChancesB++;}
        }
        public bool CanClose(bool home){
            int own=home?A:B,other=home?B:A;
            return !GameOver && (own==20 || (own>=14 && own>other));
        }
        public string Banner {
            get{
                if(A==20 && B==20)return "DECIDING POINT";
                bool home=CanClose(true);
                if(!home && !CanClose(false))return "";
                string label=(home?GamesA:GamesB)==1?"MATCH POINT":"GAME POINT";
                int remaining=Math.Abs(A-B);
                return remaining>1?remaining+" "+label:label;
            }
        }
        public Match(bool aServes){AServes=aServes;}
        internal void Restore(int a,int b,int gamesA,int gamesB,bool server,bool swapped,bool interval){
            if(a+b==A+B+1 && !GameOver)CountPlayedPoint();
            if(a+b<A+B)ChancesA=ChancesB=0;
            A=a;B=b;GamesA=gamesA;GamesB=gamesB;AServes=server;Swapped=swapped;Interval=interval;
        }
        public void Point(bool aWon)
        {
            if(GameOver || Finished) throw new InvalidOperationException("Game is over");
            CountPlayedPoint();
            if(aWon) A++; else B++;
            AServes=aWon;
            Interval=(aWon?A:B)==8 && (aWon?B:A)<8;
            if(Interval && GamesA==1 && GamesB==1) Swapped=!Swapped;
            if(GameOver){if(aWon) GamesA++; else GamesB++;}
        }
        public void NextGame()
        {
            if(!GameOver || Finished) throw new InvalidOperationException("No next game");
            Swapped=!Swapped; A=B=ChancesA=ChancesB=0; Interval=false;
        }
    }
}
