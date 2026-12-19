using System;

namespace Featherline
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

        public Match(bool aServes){AServes=aServes;}
        internal void Restore(int a,int b,int gamesA,int gamesB,bool server,bool swapped,bool interval){
            A=a;B=b;GamesA=gamesA;GamesB=gamesB;AServes=server;Swapped=swapped;Interval=interval;
        }
        public void Point(bool aWon)
        {
            if(GameOver || Finished) throw new InvalidOperationException("Game is over");
            if(aWon) A++; else B++;
            AServes=aWon;
            Interval=(aWon?A:B)==8 && (aWon?B:A)<8;
            if(Interval && GamesA==1 && GamesB==1) Swapped=!Swapped;
            if(GameOver){if(aWon) GamesA++; else GamesB++;}
        }
        public void NextGame()
        {
            if(!GameOver || Finished) throw new InvalidOperationException("No next game");
            Swapped=!Swapped; A=B=0; Interval=false;
        }
    }
}
