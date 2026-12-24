using System;
using System.IO;
using UnityEngine;

namespace FeatherLine {
 public sealed partial class CourtView {
    void InitTourCheck(string[] args){
        bool restore=Array.IndexOf(args,"--tour-restore")>=0;
        if(!restore && Array.IndexOf(args,"--tour-check")<0)return;
        verify=true;Application.runInBackground=true;
        checkFolder=Path.Combine(Application.temporaryCachePath,"TourCheck09");
        Directory.CreateDirectory(checkFolder);activeSlot=0;
        StartCoroutine(TourCheck(restore));
    }
    System.Collections.IEnumerator TourCheck(bool restore){
        yield return null;yield return null;
        try{
            void Check(bool ok,string msg){if(!ok)throw new Exception("Tour "+msg+" "+tourNote);}
            if(!restore){
                foreach(string suffix in new[]{"",".bak",".tmp"})File.Delete(TourFile+suffix);
                Open(Page.Home);instantKeys=true;selected=5;Measure();Lobby();
                var cloth=player.Find("Chest/Shirt");
                var hip=player.Find("Hips");var mesh=cloth.GetComponent<MeshFilter>().sharedMesh;
                var reference=new Vector3[88];
                float max=0;
                for(int n=0;n<=180;n++){
                    human.Idle(n/30f);
                    var vertices=mesh.vertices;
                    for(int k=0;k<reference.Length;k++){
                        var hem=hip.InverseTransformPoint(cloth.TransformPoint(vertices[k]));
                        if(n==0)reference[k]=hem;
                        max=Mathf.Max(max,Vector3.Distance(hem,reference[k]));
                    }
                    if(n==0||n==39||n==118)Capture("Idle"+n);
                }
                Debug.Log("HEM_MAX_MM "+max*1000);
                Check(max<.002f,"waist anchor");
                SelectItem(5);Check(page==Page.Tour && tour.Valid(),"route");
                Capture("TourDraw");
                StartTourMatch();Check(touring && !watching,"play");Capture("TourServe");
                for(int i=0;i<200000 && duel.State!=RallyState.Final;i++){
                    if(duel.State==RallyState.Serve && duel.Score.AServes)duel.Input(Shot.Clear,1,5);
                    if(duel.BreakSeconds>0)duel.SkipBreak();
                    duel.Step(0,0,false);
                }
                Check(FinishTour() && tour.serial==1,"settlement");
                FinishTour();Check(tour.serial==1,"duplicate");
                EnterFilm(true);
                Check(duel.Film.Current.won==false && duel.Film.Total==duel.Points,"coach");
                Capture("Coach09");var drill=duel.Film.Current.drill;CoachTraining();
                Check(!touring && !singles && practice.Mode==drill,"coach training");Open(Page.Home);SelectItem(5);
                Check(!tour.PlayerMatch,"pair");
                StartTourMatch();Check(watching,"spectate");
                // The first exchange can last longer than 24 seconds. Let it finish
                // within the existing match simulation budget, without rendering every tick.
                for(int i=0;i<240000 && duel.Points<1;i++)duel.SpectateStep(tour.Level(nearId,farId),WorldTour.Style(nearId));
                Present(true);
                Debug.Log("TOUR_FIRST_POINT shots="+duel.Rally+" seconds="+duel.Film.Duration);
                Check(duel.Film.Total>0,"AI point");Capture("Watch09");
                EnterFilm();Capture("Replay09");LeaveFilm();
                for(int k=0;k<240000 && duel.State!=RallyState.Final;k++){
                    if(duel.BreakSeconds>0)duel.SkipBreak();
                    duel.SpectateStep(tour.Level(nearId,farId),WorldTour.Style(nearId));
                }
                Check(FinishTour() && tour.serial==2,"AI finish");ReturnTour();
                while(tour.serial<44)SimTourGuarded();
                tourTab=1;Capture("TourRanks");tourTab=2;Capture("TourNews");tourTab=3;historyYear=0;Capture("TourHistory");
                Debug.Log("TOUR_SAVED "+JsonUtility.ToJson(tour));
            }else{
                SelectItem(5);
                Check(tour!=null && tour.serial==44 && tour.Year==2029 && tour.champions.Length==6 && tour.Valid(),"resume");
                Debug.Log("TOUR_LOADED "+JsonUtility.ToJson(tour));
                SimTourGuarded();File.WriteAllText(TourFile,"{");EnterTour();
                Check(tour.serial==44,"backup");SimTourGuarded();
                LeaveTour();SelectItem(0);Check(!touring && !watching && FriendTag=="LIN","exit");
                foreach(string suffix in new[]{"",".bak",".tmp"})File.Delete(TourFile+suffix);
            }
            Debug.Log("TOUR_PLAYER_PASS restore="+restore);Application.Quit();
        }catch(Exception e){Debug.LogException(e);Application.Quit(5);}
    }
    void SimTourGuarded(){
        int serial=tour.serial;SimTour(false);
        if(tour.serial!=serial+1)throw new Exception("No progress "+tourNote);
    }
 }
}
