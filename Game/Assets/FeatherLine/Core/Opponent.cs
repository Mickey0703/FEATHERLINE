using System;
namespace FeatherLine
{
    // This component receives a visible preparation pose and past strokes only.
    public sealed class Opponent
    {
        double shortBias,lateral;
        int observations,run;
        public int Adjustment {get;private set;}
        public bool Fooled {get;private set;}
        public int WrongSteps;
        public double SideBias {get{return observations<3?0:lateral;}}
        public double DepthBias {get{return observations<3?0:shortBias;}}
        static readonly double[] errorRate={.027,.018,.011,.005,0};
        public static double ErrorRate(int tier,Practice p){
            // Fatigue and a stretched contact reduce control, even on a safe line.
            double reach=Math.Min(1,Math.Abs(p.Contact.X-p.X));
            double tired=Math.Max(0,1-p.Energy/55);
            return errorRate[tier]*(1+.35*reach+.45*tired);
        }
        public void Observe(V3 opponentEnd,Shot kind){
            observations++;
            lateral=.73*lateral+.27*Math.Sign(opponentEnd.X);
            shortBias=.73*shortBias+.27*(kind==Shot.Drop?1:-1);
        }
        public void BetweenPoints(bool playerWin,bool dynamic){
            if(!dynamic){run=Adjustment=0;return;}
            int d=playerWin?1:-1;
            run=run*d>0?run+d:d;
            if(Math.Abs(run)>=3){Adjustment=Math.Max(-1,Math.Min(1,Adjustment+d));run=0;}
        }
        public double ReadDepth(Shot? visible,int level){
            double learned=DepthBias*(.26+.19*level);
            if(!visible.HasValue)return -3.65+learned;
            double weight=.68-.07*level;
            return -3.65+learned*.42+(visible==Shot.Drop?2.15:-2.1)*weight;
        }
        public void Resolve(bool changed,double velocity,double previousGoal,double actualGoal){
            Fooled=changed && (previousGoal+3.65)*(actualGoal+3.65)<0 &&
                velocity*(actualGoal+3.65)<-.12;
            if(Fooled)WrongSteps++;
        }
    }
}
