using System;
using System.IO;

namespace FeatherLine {
    public sealed class PlayerStats {
        public int Smashes,Peak,SpeedSum,Winners,Forced,Unforced,Front,Middle,Rear;
        public double Metres;
        public int Average {get{return Smashes==0?0:(int)Math.Round((double)SpeedSum/Smashes);}}
        internal void Smash(int speed){
            Smashes++;Peak=Math.Max(Peak,speed);SpeedSum+=speed;
        }
        internal void Write(BinaryWriter w){
            w.Write(Smashes);w.Write(Peak);w.Write(SpeedSum);w.Write(Winners);
            w.Write(Forced);w.Write(Unforced);w.Write(Front);w.Write(Middle);w.Write(Rear);
            w.Write((float)Metres);
        }
        internal void Read(BinaryReader r){
            Smashes=r.ReadInt32();Peak=r.ReadInt32();SpeedSum=r.ReadInt32();Winners=r.ReadInt32();
            Forced=r.ReadInt32();Unforced=r.ReadInt32();Front=r.ReadInt32();Middle=r.ReadInt32();Rear=r.ReadInt32();
            Metres=r.ReadSingle();
        }
    }
    public sealed class MatchStats {
        public readonly PlayerStats A=new PlayerStats(),B=new PlayerStats();
        public int Rallies,Shots,Longest;
        internal void Close(Singles match,Flight path,bool pressure){
            Rallies++;Shots+=match.Rally;Longest=Math.Max(Longest,match.Rally);
            var striker=match.LastA?A:B;
            if(match.Reason==Finish.Winner){
                striker.Winners++;
                double z=path.Last.P.Z;
                if(z<=1.98)striker.Front++;else if(z<4.5)striker.Middle++;else striker.Rear++;
            }else if(pressure)striker.Forced++;else striker.Unforced++;
        }
        internal void Write(BinaryWriter w){
            w.Write(Rallies);w.Write(Shots);w.Write(Longest);B.Write(w);A.Write(w);
        }
        internal void Read(BinaryReader r){
            Rallies=r.ReadInt32();Shots=r.ReadInt32();Longest=r.ReadInt32();A.Read(r);B.Read(r);
        }
    }
    public enum Segment : byte { Live,Entrance,Replay,Award }
    public sealed partial class Singles {
        public Segment Show;
        public float ShowTime;
        public float ReplaySpan;
        public void BeginHighlight(){
            Show=Segment.Replay;ShowTime=0;
            ReplaySpan=(float)Math.Min(3.52,Film.Duration/.55);
        }
        public void SettlePoint(double dt){
            if(State==RallyState.Play || State==RallyState.Serve)return;
            double end=Timer+dt;
            while(Timer<end && (Timer<.35 || !Home.Settled || !Away.Settled)){
                Home.Move(0,0,false);Away.Move(0,0,false);
                Timer+=Practice.Tick;
            }
        }
        public bool PointSettled {get{return Timer>=.35 && Home.Settled && Away.Settled;}}
        public MatchStats GameStats=new MatchStats(),AllStats=new MatchStats();
        bool underPressure;
        public static int SmashSpeed(Practice hitter,Flight path,bool serve){
            if(serve || hitter.Stroke!=Shot.Smash || hitter.Contact.Y<2.12 || path==null)return 0;
            return (int)Math.Round(path.Path[0].V.Norm*3.6);
        }
        void TrackStroke(Practice p,Flight path){
            underPressure=!Service && (Math.Abs(p.Contact.X-p.X)>.9 || p.Contact.Y-p.Height<1 ||
                p.VX*p.VX+p.VZ*p.VZ>20.25);
            int speed=SmashSpeed(p,path,Service);
            if(speed==0)return;
            (LastA?GameStats.A:GameStats.B).Smash(speed);
            (LastA?AllStats.A:AllStats.B).Smash(speed);
        }
        static double Travel(Practice p,double x,double z){
            double dx=p.X-x,dz=p.Z-z;
            return Math.Sqrt(dx*dx+dz*dz);
        }
    }
}
