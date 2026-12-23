using UnityEngine;
namespace FeatherLine
{
    public sealed partial class CourtView
    {
        System.Collections.IEnumerator CheckSingles()
        {
            yield return null;
            foreach(char ch in "玩家电脑局点赛点交换场地总得分制胜分最长回合重开比赛"){
                if(!ui.HasCharacter(ch)){Debug.LogError("Missing character "+ch);Application.Quit(2);yield break;}
            }
            Rematch(47);
            duel.Home.X=duel.Away.X=0;duel.Home.Z=-4.35;duel.Away.Z=-3.65;
            duel.Rally=1;duel.StartFlight(false,Flight.Aim(Shot.Clear,0,4.78,1));
            while(!duel.LastA && duel.Home.Path.Last.Time-duel.Timer>.86)duel.Step(0,0,false);
            Hit(Shot.Smash);
            while(!duel.LastA && duel.Home.Path.Last.Time-duel.Timer>.52)duel.Step(0,0,false);
            Present(true);Capture("Windup");
            Hit(Shot.Drop);
            for(int i=0;i<360 && !duel.LastA;i++)duel.Step(0,0,false);
            for(int i=0;i<60;i++)duel.Step(0,0,false);
            Present(true);Capture("Deception");
            Debug.Log("DECEPTION wrongSteps="+duel.Brain.WrongSteps+" disguised="+practice.Deceived+" variant="+practice.Style);
            if(duel.Brain.WrongSteps==0 || !practice.Deceived){Application.Quit(3);yield break;}
            Rematch(47);
            if(ScoreColor(11,4,false)!=Color.white || ScoreColor(21,20,true)!=GameGold ||
                ScoreColor(12,15,true)!=Color.white){Application.Quit(5);yield break;}
            bool served=false,returned=false,interval=false,swapped=false;
            int samples=0,outside=0,breaks=0,ends=0;
            Capture("Service");
            bool motion=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--score-motion")>=0;
            if(motion)System.IO.Directory.CreateDirectory(System.IO.Path.Combine(Application.dataPath,"../ScoreMotion"));
            int frame=0;
            for(int i=0;i<90000 && duel.State!=RallyState.Final;i++){
                var m=duel.Home;
                if(duel.State==RallyState.Serve && duel.Score.AServes)Hit(Shot.Clear);
                float dx=0,dz=0;
                if(m.Phase==Stage.Incoming && duel.Games.Count!=1){
                    dx=(float)(m.Landing.X-m.X);dz=(float)(m.Landing.Z-m.Z);
                    if(m.Reached){
                        bool drop=duel.Rally%4<2;
                        aim=new Vector2(duel.Away.X>0?2.38f:-2.38f,drop?1.4f:5.8f);
                        duel.Input(drop?Shot.Drop:Shot.Smash,aim.x,aim.y);
                    }
                }
                var before=duel.State;
                float scale=Mathf.Max(.6f,Mathf.Sqrt(dx*dx+dz*dz));
                UpdateRally(1d/60,dx/scale,dz/scale,true);
                if(motion && duel.State==RallyState.BetweenGames && duel.Games.Count==2 && frame<72)
                    Capture("ScoreMotion/Score"+(frame++).ToString("000"));
                if(before!=duel.State && duel.State==RallyState.Interval){
                    interval=true;breaks++;
                    Capture("Score"+breaks);
                    Debug.Log("SCORE_COLUMNS current="+duel.Number+" previous="+duel.PreviousGames+" scores="+string.Join(" / ",duel.Games.ToArray()));
                    if(duel.Number!=breaks || duel.PreviousGames!=breaks-1){Application.Quit(4);yield break;}
                }
                if(before==RallyState.Interval && duel.Timer>=.18 && duel.Timer<.1967)Capture("Bounce"+breaks);
                if(before==RallyState.Interval && duel.Timer>=.5 && duel.Timer<.517)Capture("Transition"+breaks);
                if(before==RallyState.Interval && duel.Timer>=1 && duel.Timer<1.0167)Capture("Break"+breaks);
                if(before==RallyState.BetweenGames && duel.Timer>=.8 && duel.Timer<.817)Capture("GameEnd"+duel.Games.Count);
                if(before==RallyState.BetweenGames && duel.State==RallyState.Serve)ends++;
                if(before==RallyState.Interval && duel.State==RallyState.Serve && duel.Score.GamesA==1 && duel.Score.GamesB==1)swapped=duel.Score.Swapped;
                if(duel.State==RallyState.Play){
                    var vp=eye.WorldToViewportPoint(shuttle.position);
                    samples++;
                    if(vp.z<=0 || vp.x<0 || vp.x>1 || vp.y<0 || vp.y>1)outside++;
                    if(!served && duel.Rally==1 && duel.Timer>.62){Capture("Singles");served=true;}
                    if(!returned && duel.Rally>=3 && duel.Timer>.05){Capture("Attack");returned=true;}
                }
                if(i%300==0)yield return null;
            }
            bool done=duel.Score.Finished && interval && swapped && breaks==3 && ends==2 && served && returned;
            Debug.Log("MATCH games="+string.Join(" / ",duel.Games.ToArray())+" rallies="+duel.Points+" longest="+duel.Longest+" intervals="+breaks+" endChanges="+(ends+(swapped?1:0)));
            Debug.Log("SINGLES_CAMERA samples="+samples+" outside="+outside);
            for(int i=0;i<60;i++)UpdateRally(1d/60,0,0,false);
            Capture("MatchResult");
            Debug.Log("SCORE_STYLE winner=gold live=34 closed=30");
            int savedPoints=duel.Points;
            double savedTime=duel.Timer;
            EnterFilm();playhead=duel.Film.Duration*.72;ShowFrame();Capture("Replay");
            playhead=duel.Film.Duration;ShowFrame();LeaveFilm();
            bool preserved=duel.Points==savedPoints && duel.Timer==savedTime && !viewing;
            Debug.Log("REPLAY restored="+preserved+" frames="+duel.Film.Count+" cause="+duel.LastInsight);
            done &= preserved;
            var original=duel;
            SetSingles(false);
            bool drill=feeder.gameObject.activeSelf && !opponent.root.gameObject.activeSelf;
            SetSingles(true);
            bool resume=duel==original && duel.Score.Finished;
            Rematch(81);
            bool reset=duel.Points==0 && duel.Rally==0 && duel.State==RallyState.Serve && !duel.Score.Swapped;
            Debug.Log("MATCH_FINISHED="+done+" TRAINING="+drill+" RESUME="+resume+" RESTART="+reset);
            Application.Quit(done&&drill&&resume&&reset&&outside==0?0:1);
        }
    }
}
