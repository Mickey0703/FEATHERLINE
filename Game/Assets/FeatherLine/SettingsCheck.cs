using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FeatherLine {
    public sealed partial class CourtView {
        System.Collections.IEnumerator CheckSettings08(){
            yield return null;yield return null;
            try{
                void Check(bool ok,string reason){if(!ok)throw new Exception(reason);}
                var pipe=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                Check(pipe!=null,"URP");
                bool restore=Array.IndexOf(Environment.GetCommandLineArgs(),"--settings08-load")>=0;
                if(restore){
                    Check(quality==3 && scaleIndex==1 && samples==2 && shadows==1 && extraShadow && occlusion &&
                        !sync && cap==0 && volume==4 && adaptive && aimMode==2 && hints[6],"restore");
                    Check(pipe.msaaSampleCount==4 && Mathf.Abs(pipe.renderScale-.85f)<.001f && pipe.shadowDistance==18,"URP restore");
                    Debug.Log("OPTIONS_RESTORED scale=85 msaa=4 shadow=18 cap=60");Application.Quit();yield break;
                }
                void Set(int id,int index){
                    if(Choice(id)!=index)Change(id,index-Choice(id));
                    Check(Choice(id)==index,"setting "+id);
                }
                Set(15,0);Set(22,0);Set(16,0);Preset(1);ApplyOptions(false);
                sizeIndex=4;full=false;
                Measure();Open(Page.Home);instantKeys=true;selected=0;Capture("Home08");SelectItem(3);
                int count=0;
                for(int t=0;t<pages.Length;t++){
                    SwitchTab(t);
                    for(int j=0;j<Rows;j++){
                        selected=j;
                        int id=CurrentRows[j];
                        Check(Choice(id)>=0 && Choice(id)<CountFor(id) && !String.IsNullOrEmpty(SettingHint(id)),"value "+id);
                        PaintUI();count++;
                        foreach(char c in SettingHint(id))Check(ui.HasCharacter(c),"font "+c);
                        if(id<2 || id==15 || Locked(id))continue;
                        int n=Choice(id);Change(id,1);Check(Choice(id)==(n+1)%CountFor(id),"step "+id);
                        Change(id,-1);Check(Choice(id)==n,"reverse "+id);
                    }
                    if(t==3){Preset(2);ApplyOptions(false);}
                    instantKeys=true;selected=t==3?3:t==0?0:1;Capture("Tab"+t);
                }
                Check(count==23,"rows");
                SwitchTab(-1);Check(tab==3,"previous tab");SwitchTab(4);Check(tab==0,"next tab");
                Set(22,1);Check(Locked(21) && QualitySettings.vSyncCount==1,"sync");Set(22,0);
                Set(21,0);Set(4,4);Set(14,1);Set(13,2);Set(11,1);
                Set(2,0);Check(pipe.msaaSampleCount==1 && !occlusion && !extraShadow,"fast");
                Set(2,2);Check(pipe.msaaSampleCount==4 && occlusion && extraShadow,"detail");
                Set(17,1);Set(19,1);Check(Application.targetFrameRate==60 && quality==3,"custom");
                Check(rubber.GetFloat("_Extra")==1 && pipe.shadowDistance==18,"shadows");
                if(dlssAvailable){
                    Change(15,1);
                    if(Rebuilt)Check(Locked(17) && Locked(18) && pipe.msaaSampleCount==1,"reconstruction");
                    Set(15,0);
                }
                SelectItem(12);Check(page==Page.Home,"back");
                SelectItem(5);studioRow=6;Capture("Studio08");
                Open(Page.Pause);SelectItem(3);SelectItem(12);Check(page==Page.Pause && paused,"pause");
                instantKeys=true;Capture("Pause08");
                Debug.Log("OPTIONS_PASS count="+count+" DLSS="+dlssAvailable);Application.Quit();
            }catch(Exception e){Debug.LogException(e);Application.Quit(5);}
        }
    }
}
