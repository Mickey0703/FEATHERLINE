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
                    Check(NameChoice(24)=="WWWWWWWWWW" && NameChoice(26)=="Z" && KitChoice(27)==4,"identity restore");
                    Check(professional && rivalStyle==6,"mode restore");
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
                Measure();Open(Page.Home);instantKeys=true;selected=7;Capture("Home08");SelectItem(6);
                Check(page==Page.Help,"home guide");SelectItem(0);SelectItem(7);
                Check(page==Page.Settings,"home settings");
                int count=0;
                for(int t=0;t<pages.Length;t++){
                    SwitchTab(t);
                    for(int j=0;j<Rows;j++){
                        selected=j;
                        int id=CurrentRows[j];
                        Check(Choice(id)>=0 && Choice(id)<CountFor(id) && !String.IsNullOrEmpty(SettingHint(id)),"value "+id);
                        PaintUI();count++;
                        foreach(char c in SettingHint(id))Check(ui.HasCharacter(c),"font "+c);
                        if(id<2 || IsScaler(id) || id==24 || id==26 || Locked(id))continue;
                        int n=Choice(id);Change(id,1);Check(Choice(id)==(n+1)%CountFor(id),"step "+id);
                        Change(id,-1);Check(Choice(id)==n,"reverse "+id);
                    }
                    if(t==3){Preset(2);ApplyOptions(false);}
                    instantKeys=true;selected=t==3?3:t==0?0:1;Capture("Tab"+t);
                }
                Set(30,1);Set(31,6);SwitchTab(1);selected=0;Capture("Mode093");
                Check(count==33,"rows");
                SwitchTab(-1);Check(tab==4,"previous tab");SwitchTab(5);Check(tab==0,"next tab");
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
                SwitchTab(4);
                BeginName(24);ReadName("wwwWWwwwwW1x");ConfirmName();
                BeginName(26);ReadName("z");ConfirmName();Set(27,4);Set(25,3);
                Check(PlayerTag=="WWWWWWWWWW" && Look.kit==2 && human.Wears(Look),"single kit");
                Check(PlayerLook(true,false).tag=="Z" && PlayerLook(true,true).kit==3,"online kit");
                Check(ScoreNameWidth("Z")>NameWidth("III"),"name width");
                Capture("Identity09");
                SelectItem(12);Check(page==Page.Home,"back");
                Begin(true);Check(duel.Home.Professional && duel.AwayStyle==6,"active rules");Capture("LongScore");
                bool reduced=quiet;quiet=false;
                var score=duel.Score;
                for(int i=0;i<12;i++){score.Point(true);score.Point(false);}
                score.Point(true);score.Point(true);
                demoClock=1;PaintUI();demoClock=1.08f;Capture("PointOpening");
                demoClock=1.4f;Capture("TwoGamePoints");
                score.Point(false);demoClock=2;PaintUI();demoClock=2.4f;Capture("SecondPoint");
                score.Point(false);demoClock=3;PaintUI();demoClock=3.3f;PaintUI();
                Check(BoardShift<.01f,"point retract");
                for(int i=0;i<6;i++){score.Point(true);score.Point(false);}
                quiet=true;Capture("Deciding");
                Check(visiblePoint=="DECIDING POINT","cap");
                score.Point(true);score.NextGame();
                for(int i=0;i<11;i++){score.Point(true);score.Point(false);}
                score.Point(true);score.Point(true);score.Point(true);
                duel.Games.Add(new Singles.GameScore(21,20));Capture("ThreeMatchPoints");
                score.Point(false);Capture("TwoMatchPoints");
                score.Point(false);Capture("MatchPoint");
                quiet=reduced;demoClock=-1;
                Rematch(76);bool gameShot=false;
                for(int i=0;i<150000 && duel.State!=RallyState.Final;i++){
                    if(duel.State==RallyState.Serve && duel.Score.AServes)duel.Input(Shot.Clear,1,5);
                    if(duel.State==RallyState.BetweenGames && duel.Timer>1.2 && !gameShot){
                        Present(true);Capture("GameStats");gameShot=true;
                    }
                    if(duel.BreakSeconds>0 && duel.Timer>1.25)duel.SkipBreak();
                    duel.Step(0,0,false);
                }
                Check(gameShot && duel.State==RallyState.Final,"game summary");
                for(int k=0;k<130;k++)duel.Step(0,0,false);
                Present(true);Capture("FinalStats");
                Open(Page.Home);
                SelectItem(3);studioRow=6;Capture("Studio08");
                Open(Page.Pause);SelectItem(3);SelectItem(12);Check(page==Page.Pause && paused,"pause");
                instantKeys=true;Capture("Pause08");
                Debug.Log("OPTIONS_PASS count="+count+" DLSS="+dlssAvailable);Application.Quit();
            }catch(Exception e){Debug.LogException(e);Application.Quit(5);}
        }
    }
}
