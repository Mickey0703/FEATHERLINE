using System;
using System.IO;

namespace FeatherLine {
    // All snapshots are written in the receiver's frame (near athlete first).
    public sealed partial class Singles {
        public bool ReadyHome,ReadyAway,SyncChances;
        public int Round;
        // Old clients ignore trailing bytes. Use compact trajectories and probes only after peer confirmation.
        const int FastVersion=0x334C4646;
        public bool FastPeer {get;private set;}
        public int InputSequence {get;private set;}
        public int Acknowledged {get;private set;}
        void ReadVersion(BinaryReader r){
            if(r.BaseStream.Length-r.BaseStream.Position==8 && r.ReadInt32()==FastVersion){
                FastPeer=true;Acknowledged=r.ReadInt32();
            }
        }
        public void FriendMatch(int round){
            Friends=true;Away.Guided=true;Away.Professional=Home.Professional;Round=round;
        }
        public byte[] Controls(float x,float z,bool sprint,bool jump,bool held,Shot? shot,double u,double v){
            var data=new MemoryStream();
            var w=new BinaryWriter(data);
            w.Write(Round);w.Write(Points);w.Write(Rally);w.Write((byte)State);
            w.Write(x);w.Write(z);w.Write(sprint);w.Write(jump);w.Write(held);
            w.Write(shot.HasValue?(byte)shot.Value:(byte)255);w.Write(u);w.Write(v);
            w.Write(ReadyHome);w.Write(FastVersion);w.Write(++InputSequence);
            return data.ToArray();
        }
        public void AcceptControls(byte[] msg){
            var r=new BinaryReader(new MemoryStream(msg));
            if(r.ReadInt32()!=Round || r.ReadInt32()!=Points || r.ReadInt32()!=Rally || r.ReadByte()!=(byte)State)return;
            RemoteX=Bound(r.ReadSingle(),1);RemoteZ=Bound(r.ReadSingle(),1);RemoteSprint=r.ReadBoolean();
            if(r.ReadBoolean() && State==RallyState.Play)Away.Leap();
            if(r.ReadBoolean())Away.Hold();
            int shot=r.ReadByte();
            double u=Bound(r.ReadDouble(),3),v=Bound(r.ReadDouble(),7);
            if(shot<=2)RemoteHit((Shot)shot,u,v);
            bool ready=r.ReadBoolean();
            if(BreakSeconds>0 || State==RallyState.Final)ReadyAway=ready;
            ReadVersion(r);
        }
        static double Bound(double x,double limit){
            if(!(Math.Abs(x)<=limit))throw new InvalidDataException();
            return x;
        }
        static void Vector(BinaryWriter w,V3 p){w.Write(p.X);w.Write(p.Y);w.Write(p.Z);}
        static V3 Vector(BinaryReader r){return new V3(Bound(r.ReadDouble(),1000),Bound(r.ReadDouble(),1000),Bound(r.ReadDouble(),1000));}
        static void Athlete(BinaryWriter w,Practice p){
            foreach(double d in new[]{p.X,p.Z,p.VX,p.VZ,p.Height,p.Time,p.Clock,p.Stride,p.Swing,p.Jump,p.Energy,p.Reserve,p.AimX,p.AimZ})w.Write(d);
            Vector(w,p.Contact);Vector(w,p.Landing);
            w.Write((byte)p.Phase);w.Write((byte)(p.Style>Variant.Cross?Variant.Basic:p.Style));w.Write((byte)p.Stroke);
            w.Write(p.Armed.HasValue?(byte)p.Armed.Value:(byte)255);
            w.Write(p.Visible.HasValue?(byte)p.Visible.Value:(byte)255);
        }
        static void Athlete(BinaryReader r,Practice p){
            p.X=Bound(r.ReadDouble(),4);p.Z=Bound(r.ReadDouble(),8);
            p.VX=Bound(r.ReadDouble(),7);p.VZ=Bound(r.ReadDouble(),7);
            p.Height=Bound(r.ReadDouble(),2);p.Time=Bound(r.ReadDouble(),100000);
            p.Clock=Bound(r.ReadDouble(),100000);p.Stride=Bound(r.ReadDouble(),1000000);
            p.Swing=Bound(r.ReadDouble(),100000);p.Jump=Bound(r.ReadDouble(),100000);
            p.Energy=Bound(r.ReadDouble(),100);p.Reserve=Bound(r.ReadDouble(),100);
            p.AimX=Bound(r.ReadDouble(),4);p.AimZ=Bound(r.ReadDouble(),8);
            p.Contact=Vector(r);p.Landing=Vector(r);
            p.Phase=(Stage)r.ReadByte();p.Style=(Variant)r.ReadByte();p.Stroke=(Shot)r.ReadByte();
            int a=r.ReadByte(),v=r.ReadByte();p.Armed=a<3?(Shot?)a:null;p.Visible=v<3?(Shot?)v:null;
            if((int)p.Phase>3 || (int)p.Style>5 || (int)p.Stroke>2)throw new InvalidDataException();
        }
        static byte ShotFlags(Practice p){
            return (byte)((int)p.Style | (p.LeftHanded?16:0) | (p.Backhand?32:0) | (Math.Min(3,p.AttackRun)<<6));
        }
        static void RestoreShot(Practice p,byte flags){
            if((flags&15)>(int)Variant.Block)throw new InvalidDataException();
            p.Style=(Variant)(flags&15);p.LeftHanded=(flags&16)!=0;
            p.Backhand=(flags&32)!=0;p.AttackRun=flags>>6;
        }
        Flight sent;
        internal void RefreshFlight(){sent=null;}
        public byte[] Snapshot(){
            var data=new MemoryStream();var w=new BinaryWriter(data);
            w.Write(Round);w.Write((byte)State);w.Write(Timer);w.Write(Rally);w.Write(Longest);
            w.Write(!LastA);w.Write(!WonA);w.Write(Service);w.Write((byte)Reason);
            w.Write(TotalB);w.Write(TotalA);w.Write(WinnersB);w.Write(WinnersA);
            w.Write(ReadyHome);
            w.Write((byte)Score.B);w.Write((byte)Score.A);w.Write(!Score.AServes);
            w.Write(Score.Swapped);w.Write(Score.Interval);
            w.Write((byte)Games.Count);
            foreach(var g in Games){w.Write((byte)g.B);w.Write((byte)g.A);}
            Athlete(w,Away);Athlete(w,Home);
            var f=Away.Path;
            bool fresh=f!=null && f!=sent;
            w.Write(fresh);sent=f;
            if(fresh){
                w.Write((byte)f.Result);w.Write(f.TapeTouch);w.Write(f.Clearance);w.Write(f.Peak);
                w.Write(f.NetContact.HasValue);
                if(f.NetContact.HasValue){
                    var n=f.NetContact.Value;Vector(w,n.P);Vector(w,n.V);w.Write(n.Time);Vector(w,f.ExitVelocity);
                }
                // Standard flights can be integrated from the striker's exact launch state.
                // Preserve full samples for custom cuts and net impacts.
                if(FastPeer && f.StandardFlight && !f.NetContact.HasValue){
                    var launch=(LastA?Home:Away).Path.Path[0];
                    w.Write((ushort)0);Vector(w,launch.P);Vector(w,launch.V);
                }else{
                    w.Write((ushort)f.Path.Count);
                    foreach(var s in f.Path){
                        w.Write((float)s.P.X);w.Write((float)s.P.Y);w.Write((float)s.P.Z);
                        w.Write((float)s.V.X);w.Write((float)s.V.Y);w.Write((float)s.V.Z);
                    }
                }
                w.Write(f.Last.Time);Vector(w,f.Last.P);
            }
            // A marked extension keeps live stroke packets unchanged.
            if(Show!=Segment.Live || (State!=RallyState.Serve && State!=RallyState.Play)){
                w.Write(0x34564654);w.Write((byte)Show);w.Write(ShowTime);
                if(Show==Segment.Replay)w.Write(ReplaySpan);
                w.Write(Film.Total>0 && Film.Current.highlight);
            }
            // Keep play packets small. Only send the host's tables at a break or full time.
            if(BreakSeconds>0 || State==RallyState.Final){
                w.Write(0x34545346);GameStats.Write(w);AllStats.Write(w);
                if(State==RallyState.Final)
                    for(int i=0;i<40;i++)w.Write((float)Film.PositionTime[1-i/20,i%20]);
            }
            if(SyncChances){
                w.Write((byte)Score.ChancesB);w.Write((byte)Score.ChancesA);
                w.Write((byte)Score.TotalChancesB);w.Write((byte)Score.TotalChancesA);
            }
            // Receiver's local athlete first. Keep the base pose readable by previous clients.
            w.Write(Home.Professional);
            w.Write(ShotFlags(Away));w.Write(ShotFlags(Home));
            w.Write(FastVersion);w.Write(Acknowledged);
            return data.ToArray();
        }
        public void Mirror(byte[] msg){
            var r=new BinaryReader(new MemoryStream(msg));
            var before=State;
            int round=r.ReadInt32();
            if(round!=Round){Film=new RallyFilm();GameStats=new MatchStats();AllStats=new MatchStats();}
            var state=(RallyState)r.ReadByte();
            if(state!=State || round!=Round)ReadyHome=false;
            if(round!=Round)Score.RestoreChances(0,0,0,0);
            Round=round;State=state;Timer=Bound(r.ReadDouble(),100000);
            Rally=r.ReadInt32();Longest=r.ReadInt32();LastA=r.ReadBoolean();WonA=r.ReadBoolean();
            Service=r.ReadBoolean();Reason=(Finish)r.ReadByte();
            TotalA=r.ReadInt32();TotalB=r.ReadInt32();WinnersA=r.ReadInt32();WinnersB=r.ReadInt32();
            ReadyAway=r.ReadBoolean();
            int a=r.ReadByte(),b=r.ReadByte();bool server=r.ReadBoolean(),swap=r.ReadBoolean(),interval=r.ReadBoolean();
            int count=r.ReadByte(),wins=0;
            if(count>3 || a>21 || b>21 || (int)state>5)throw new InvalidDataException();
            Games.Clear();
            for(int i=0;i<count;i++){
                int x=r.ReadByte(),y=r.ReadByte();
                Games.Add(new GameScore(x,y));if(x>y)wins++;
            }
            Score.Restore(a,b,wins,count-wins,server,swap,interval);
            Athlete(r,Home);Athlete(r,Away);
            if(r.ReadBoolean()){
                Flight f=new Flight();
                f.Result=(Verdict)r.ReadByte();f.TapeTouch=r.ReadBoolean();f.Clearance=r.ReadDouble();f.Peak=r.ReadDouble();
                if(r.ReadBoolean()){
                    f.NetContact=new Sample(Vector(r),Vector(r),r.ReadDouble());f.ExitVelocity=Vector(r);
                }
                int n=r.ReadUInt16();
                if(n==0){
                    var start=Vector(r);var velocity=Vector(r);
                    if(velocity.Norm>150 || start.Y<0 || start.Y>5)throw new InvalidDataException();
                    var rebuilt=Flight.Launch(start,velocity);
                    f.Path.AddRange((LastA?rebuilt:rebuilt.Opposite()).Path);
                }else if(n<2 || n>2401)throw new InvalidDataException();
                for(int i=0;i<n;i++){
                    var p=new V3(Bound(r.ReadSingle(),100),Bound(r.ReadSingle(),100),Bound(r.ReadSingle(),100));
                    var v=new V3(Bound(r.ReadSingle(),1000),Bound(r.ReadSingle(),1000),Bound(r.ReadSingle(),1000));
                    f.Path.Add(new Sample(p,v,i*Flight.Step));
                }
                double end=Bound(r.ReadDouble(),11);f.Path[f.Path.Count-1]=new Sample(Vector(r),f.Last.V,end);
                Home.Path=f;Away.Path=f.Opposite();
            }
            long remaining=r.BaseStream.Length-r.BaseStream.Position;
            Show=Segment.Live;ShowTime=0;
            bool? highlight=null;
            if(State!=RallyState.Play && State!=RallyState.Serve && before==RallyState.Play && Home.Path!=null)
                Film.RemoteSample(this,true);
            if(remaining>15){
                if(r.ReadInt32()!=0x34564654)throw new InvalidDataException();
                Show=(Segment)r.ReadByte();ShowTime=(float)Bound(r.ReadSingle(),30);
                if((int)Show>3)throw new InvalidDataException();
                if(Show==Segment.Replay){ReplaySpan=(float)Bound(r.ReadSingle(),4);remaining-=4;}
                highlight=r.ReadBoolean();remaining-=10;
            }
            if(remaining>15 && r.ReadInt32()==0x34545346){
                GameStats.Read(r);AllStats.Read(r);
                if(State==RallyState.Final)
                    for(int i=0;i<40;i++)Film.PositionTime[i/20,i%20]=Bound(r.ReadSingle(),100000);
                remaining=r.BaseStream.Length-r.BaseStream.Position;
            }
            if(remaining==12 || remaining==13 || remaining==15)
                Score.RestoreChances(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
            bool details=remaining==11 || remaining==15;
            Home.Professional=Away.Professional=(details || remaining==9 || remaining==13) && r.ReadByte()==1;
            if(details){
                RestoreShot(Home,r.ReadByte());RestoreShot(Away,r.ReadByte());
                if(State!=RallyState.Serve && Home.Path!=null)
                    Home.Path.Spinning=Away.Path.Spinning=(LastA?Home:Away).Style==Variant.Spin;
            }
            ReadVersion(r);
            if(State==RallyState.Serve)Home.Path=Away.Path=null;
            else if(Home.Path==null)throw new InvalidDataException();
            else if(State==RallyState.Play)Film.RemoteSample(this,false);
            else if(before==RallyState.Play && highlight.HasValue)Film.Current.highlight=highlight.Value;
        }
    }
}
