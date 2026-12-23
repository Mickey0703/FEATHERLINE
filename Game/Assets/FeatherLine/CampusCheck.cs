using System;
using System.IO;
using UnityEngine;

namespace FeatherLine
{
    public sealed partial class CourtView
    {
        void InitCampusCheck(string[] args){
            bool resume=Array.IndexOf(args,"--campus-restore")>=0;
            if(!resume && Array.IndexOf(args,"--campus-check")<0)return;
            verify=true;Application.runInBackground=true;
            checkFolder=Path.Combine(Application.temporaryCachePath,"CampusCheck08");
            Directory.CreateDirectory(checkFolder);
            activeSlot=0;
            StartCoroutine(CampusCheck(resume));
        }
        System.Collections.IEnumerator CampusCheck(bool resume){
            yield return null;
            try{
                void Check(bool ok,string label){if(!ok)throw new Exception("Campus "+label+" "+campusNotice);}
                if(!resume){
                    foreach(string suffix in new[]{"",".bak",".tmp"})File.Delete(SeasonPath+suffix);
                    activeCard=new PlayerCard{tag="YAN",bat=1,line=2,kit=2,drill=2};
                    instantKeys=true;selected=6;Capture("CampusHome");
                    SelectItem(6);Check(page==Page.Campus,"menu");
                    CampusAction(0);CampusAction(0);
                    Check(campusPlay && practice.Mode==Drill.Alternate,"test route");
                    for(int i=0;i<6000 && !practice.Complete;i++){
                        if(practice.Phase==Stage.Incoming && practice.Reached){
                            var g=practice.Goal;practice.Request(g.Z>3?Shot.Clear:Shot.Drop,g.X,g.Z);
                        }
                        practice.Step(0,0,false);
                    }
                    Check(CampusFinished() && season.week==2 && season.potential==12,"test");
                    BackToCalendar();CampusAction(0);
                    Check(singles && FriendTag=="HE" && duel.Home.PowerFactor>1,"match route");
                    for(int i=0;i<160000 && duel.State!=RallyState.Final;i++){
                        if(duel.State==RallyState.Serve && duel.Score.AServes)duel.Input(Shot.Clear,1,5);
                        if(duel.BreakSeconds>0)duel.SkipBreak();
                        duel.Step(0,0,false);
                    }
                    Check(CampusFinished() && season.week==3,"final");
                    CampusFinished();Check(season.week==3,"duplicate");
                    BackToCalendar();Capture("CampusOffers");
                    CampusAction(3);Check(season.sponsor==1,"contract");
                    if(!season.starter)ResolveWeek(WeekAction.Match,2,1);else CampusAction(1);
                    Check(season.week==4 && season.starter,"selection");Capture("CampusLeague");
                    CampusAction(0);Check(FriendTag=="LU","draw");
                    ResolveWeek(WeekAction.Match,2,0);BackToCalendar();
                    Check(season.week==5 && season.points[0]==3,"league");
                    Debug.Log("CAMPUS_SAVED "+JsonUtility.ToJson(season));
                }else{
                    SelectItem(6);
                    Check(season.week==5 && season.sponsor==1 && season.points[0]==3 && season.wins[1]==1 &&
                        PlayerTag=="YAN" && activeCard.line==2 && activeCard.bat==1,"resume");
                    Debug.Log("CAMPUS_LOADED "+JsonUtility.ToJson(season));
                    int cash=season.cash;
                    CampusAction(3);Check(ReadSeason(SeasonPath+".bak").week==4,"manual backup");
                    CampusAction(4);CampusAction(4);Check(season.week==4,"rollback");
                    CampusAction(4);CampusAction(4);Check(season.week==5 && season.cash==cash,"undo");
                    CampusAction(2);ResolveWeek(WeekAction.Match,2,0);CampusAction(1);
                    ResolveWeek(WeekAction.Match,2,1);ResolveWeek(WeekAction.Match,2,0);ResolveWeek(WeekAction.Match,2,1);
                    Check(season.Done && season.pro && season.points[0]==9 && season.Rank(0)==1,"finish");
                    Capture("CampusFinal");
                    File.WriteAllText(SeasonPath,"{");EnterCampus();
                    Check(season.week==10 && season.qualified,"backup");
                    Check(ResolveWeek(WeekAction.Match,2,1) && ReadSeason(SeasonPath).pro,"repair");
                    LeaveCampus();SelectItem(0);
                    Check(!campusPlay && FriendTag=="LIN" && duel.Home.PowerFactor==activeCard.Power,"normal singles");
                    foreach(string suffix in new[]{"",".bak",".tmp"})File.Delete(SeasonPath+suffix);
                }
                Debug.Log("CAMPUS_PASS restore="+resume);Application.Quit();
            }catch(Exception e){Debug.LogException(e);Application.Quit(5);}
        }
    }
}
