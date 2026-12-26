using System;
using UnityEngine;
namespace FeatherLine {
 public sealed partial class CourtView {
    System.Collections.IEnumerator BroadcastCheck(){
        yield return null;yield return null;
        try{
            quiet=false;demoClock=10;speedReadout=true;
            Open(Page.Home);instantKeys=true;Capture("KeyHome");
            Open(Page.Help);Capture("KeyHelp");
            Begin(false);SetDrill(Drill.Centre);Capture("KeyTraining");
            Begin(true);
            void Scene(Segment s,float t,string name){
                duel.Show=s;duel.ShowTime=t;PaintShow();Capture(name);
            }
            Scene(Segment.Entrance,2.65f,"Entry94");
            ClearScene();duel.Show=Segment.Live;
            // A sprinting jumper must finish landing before the replay covers the court.
            duel.FriendMatch(1);duel.Rally=8;
            duel.Home.Contact=new V3(0,2.75,-1.5);
            duel.Home.Stroke=Shot.Smash;
            duel.StartFlight(true,Flight.Guided(duel.Home.Contact,Shot.Smash,1.7,3.2));
            duel.Home.Leap();
            while(duel.State==RallyState.Play)duel.Step(1,0,true);
            if(duel.Home.Height<=0 || duel.State!=RallyState.Point)throw new Exception("jump setup");
            duel.BeginHighlight();
            float span=duel.ReplaySpan;
            for(int i=0;i<80 && duel.Show==Segment.Replay;i++){
                AdvanceShow(.075f,false);
                if(duel.Show!=Segment.Replay)break;
                if(duel.ShowTime>=Lead-WipeHalf && !duel.PointSettled)throw new Exception("early wipe");
                if(duel.ShowTime>=Lead+span && (playhead<duel.Film.Duration-.001 || arc.positionCount!=0))
                    throw new Exception("missing landing");
            }
            if(duel.State!=RallyState.Serve || duel.Show!=Segment.Live || duel.Points!=1 ||
               duel.Home.Phase!=Stage.Ready || duel.Away.Phase!=Stage.Ready || duel.Timer!=0)
                throw new Exception("did not resume at serve");
            Debug.Log("FLOW_PASS span="+span);
            Capture("NextServe");
            Rematch(47);
            for(int round=0;round<2;round++){
                for(int i=0;i<14;i++)duel.Score.Point(true);
                duel.Home.Contact=new V3(.4,2.66,-3.5);duel.Home.Stroke=Shot.Smash;
                duel.Home.Style=Variant.Jump;duel.Home.AttackRun=2;
                duel.Rally=6;
                duel.StartFlight(true,Flight.Guided(duel.Home.Contact,Shot.Smash,2.32,4));
                duel.Away.X=2.2;
                Present(true);PaintUI();demoClock+=.35f;
                if(round==0)Capture("Speed94");
                while(duel.State==RallyState.Play)duel.Step(0,0,false);
                if(!duel.Film.Current.highlight || duel.GameStats.A.Smashes!=1)throw new Exception("selection");
                duel.Timer=1.8;Present(true);
                if(round==0){Capture("Break94");duel.Continue();}
            }
            duel.BeginHighlight();
            Scene(Segment.Replay,Lead-.18f,"WipeIn");
            Scene(Segment.Replay,Lead,"Mark94");
            Scene(Segment.Replay,Lead+duel.ReplaySpan*.56f,"Slow94");
            Scene(Segment.Replay,Lead+SlowTime-.6f,"LandingTail");
            Scene(Segment.Replay,Lead+SlowTime-.17f,"WipeOut");
            Scene(Segment.Award,Lead,"Covered");
            demoClock+=1;
            for(int frame=0;frame<=225;frame++){
                duel.ShowTime=Lead+frame/60f;PaintShow();
            }
            Scene(Segment.Award,Lead+.45f,"CupDip");
            Scene(Segment.Award,Lead+1.23f,"CupRise");
            Scene(Segment.Award,4.6f,"Cup94");
            ClearScene();duel.Show=Segment.Live;Present(true);Capture("Final94");
            Rematch(3);duel.Difficulty=2;
            for(int k=0;k<240000 && duel.State!=RallyState.Final;k++){
                if(duel.BreakSeconds>0)duel.SkipBreak();
                duel.SpectateStep(3,1);
            }
            if(duel.State!=RallyState.Final || duel.AllStats.Rallies!=duel.Points)throw new Exception("full match");
            duel.Timer=2;Present(true);
            chart=0;Capture("Match94");chart=1;Capture("Landing94");chart=2;Capture("Heat94");
            var film=duel.Film;int best=film.Highlight(-1,1);
            if(best<0)throw new Exception("missing highlights");
            film.Select(best);playhead=film.Duration*.8;viewing=highlightOnly=true;
            ShowFrame();Capture("Playlist94");LeaveFilm();
            QueueHighlights(true);demoClock+=WipeHalf+.01f;
            if(!FilmInput() || !highlightOnly || !viewing)throw new Exception("highlight transition in");
            demoClock+=1;QueueHighlights(false);demoClock+=WipeHalf+.01f;
            if(!FilmInput() || viewing || highlightOnly)throw new Exception("highlight transition out");
            Debug.Log("BROADCAST_PASS");Application.Quit();
        }catch(Exception e){Debug.LogException(e);Application.Quit(5);}
    }
 }
}
