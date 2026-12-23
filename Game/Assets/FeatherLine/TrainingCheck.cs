using UnityEngine;
namespace FeatherLine
{
    public sealed partial class CourtView
    {
        System.Collections.IEnumerator CheckTraining()
        {
            yield return null;
            int outside=0,frames=0;
            foreach(char ch in "定点喂球四角步法随机落点现在击球进攻高远吊移动入界"){
                if(!ui.HasCharacter(ch)){Debug.LogError("Missing HUD glyph "+ch);Application.Quit(2);yield break;}
            }
            Debug.Log("HUD_FONT_OK "+ui.name);
            for(int test=0;test<3;test++){
                SetDrill((Drill)test);
                var m=practice;
                for(int i=0;i<4200 && m.Hits<6;i++){
                    double dx=m.Landing.X-m.X,dz=m.Landing.Z-m.Z;
                    bool move=test!=0 && m.Phase!=Stage.Ready;
                    if(m.Reached)Choose((Shot)(m.Hits%3));
                    Advance(1d/60,move&&System.Math.Abs(dx)>.18?System.Math.Sign(dx):0,
                        move&&System.Math.Abs(dz)>.18?System.Math.Sign(dz):0,true);
                    if(m.Phase==Stage.Incoming||m.Phase==Stage.Returning){
                        Vector3 vp=eye.WorldToViewportPoint(shuttle.position);
                        if(vp.z<=0||vp.x<0||vp.x>1||vp.y<0||vp.y>1)outside++;
                        frames++;
                    }
                    if(test==0 && i==154){
                        Capture("Feed");
                    }
                    if(test==0 && m.Hits==1 && m.Swing<.017)Capture("Contact");
                    if(test==1 && i==116)Capture("Footwork");
                    if(test==2 && i==150){broadcast=true;SetCamera(true);Capture("Broadcast");}
                    if(i%150==0)yield return null;
                }
                Debug.Log("DRILL "+m.Mode+" hits="+m.Hits+" attempts="+m.Attempts);
                if(m.Hits<6 || m.Attempts>6){Debug.LogError("Feed test failed");Application.Quit(1);yield break;}
            }
            Debug.Log("TRACKED samples="+frames+" offscreen="+outside);
            SwitchLab();
            bool ok=lab && !player.gameObject.activeSelf && flight!=null;
            SwitchLab();
            ok &= !lab && player.gameObject.activeSelf;
            Debug.Log("LAB_TOGGLE_OK "+ok);
            Application.Quit(outside==0 && ok?0:1);
        }
    }
}
