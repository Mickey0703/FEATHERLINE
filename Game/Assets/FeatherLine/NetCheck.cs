using System.Collections;
using UnityEngine;

namespace FeatherLine
{
    public sealed partial class CourtView
    {
        IEnumerator NetCheck()
        {
            Begin(true);
            hints[2]=false;
            int frame=0;
            var dir=System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath,"../NetFrames"));
            System.IO.Directory.CreateDirectory(dir);
            for(int scene=0;scene<2;scene++){
                Rematch(47);
                duel.Away.X=-2.5;duel.Away.Z=-6.4;
                var p=duel.Home;
                var path=scene==0?
                    Flight.Launch(new V3(.85,2.84,-2.28),new V3(0,-36,45)):
                    Flight.Aim(Shot.Smash,0,4,1);
                p.X=path.Path[0].P.X-.22;p.Z=path.Path[0].P.Z-.33;
                p.Leap();p.Stroke=Shot.Smash;
                for(int i=0;i<24;i++)p.Move(0,0,false);
                p.Contact=path.Path[0].P;p.Swing=0;
                duel.Rally=2;duel.StartFlight(true,path);
                bool floatingPoint=false,hitGround=false;
                for(int i=0;i<144;i++){
                    duel.Step(0,0,false);
                    if(duel.State==RallyState.Point){
                        hitGround=true;
                        if(p.Height>.03)floatingPoint=true;
                    }
                    if(i%2!=0)continue;
                    Present(false);
                    eye.transform.position=scene==0?new Vector3(5,1.8f,-2.12f):new Vector3(8.45f,3.45f,-1.1f);
                    eye.transform.LookAt(new Vector3(0,1.23f,scene==0?-1.26f:-.48f));
                    eye.fieldOfView=scene==0?42:45;
                    Capture("NetFrames/Shot"+frame.ToString("000"));
                    frame++;
                    if(i%12==0)yield return null;
                }
                Debug.Log("NET_MOTION result="+path.Result+" brush="+path.TapeTouch+" netTime="+path.NetContact.Value.Time.ToString("F3")+" floorTime="+path.Last.Time.ToString("F3")+" endZ="+path.Last.P.Z.ToString("F2")+" airborneAtPoint="+floatingPoint+" landed="+(p.Height==0)+" points="+duel.Points);
                if(!hitGround || duel.Points!=1 || p.Height>0 || (scene==0 && !floatingPoint) || (scene==1 && !path.TapeTouch)){
                    Application.Quit(1);yield break;
                }
            }
            Application.Quit();
        }
    }
}
