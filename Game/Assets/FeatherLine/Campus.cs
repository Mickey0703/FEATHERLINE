using System;
using System.IO;
using UnityEngine;

namespace FeatherLine
{
    public sealed partial class CourtView
    {
        CampusSeason season;
        bool campusPlay,confirmRestore,saveFailed,setupInjury,setupAge,setupRetire,blockedSlot;
        int fixtureWeek,fixtureRival,campusRow;
        string campusNotice="",checkFolder;
        string SeasonPath=>Path.Combine(checkFolder??Application.persistentDataPath,"campus-"+activeSlot+".json");
        int OpponentStyle=>touring?WorldTour.Style(farId):campusPlay?fixtureRival%WorldTour.Styles.Length:rivalStyle;
        int OpponentLevel=>!watching && difficulty==4?4:touring?(watching?tour.Level(farId,nearId):Mathf.Clamp(difficulty+tour.Level(farId,0)-2,0,4)):campusPlay?Mathf.Clamp(difficulty+(season.Strength(fixtureRival)-1)/2,0,4):difficulty;
        string CampusPrompt=>saveFailed?"保存失败    Enter 重试":"已保存    Enter 返回周历";
        CampusSeason ReadSeason(string path){
            if(!File.Exists(path))return null;
            try{
                string raw=File.ReadAllText(path);
                var s=JsonUtility.FromJson<CampusSeason>(raw);
                return s!=null && s.Valid() && Decode(s.card)!=null && JsonUtility.ToJson(s)==raw?s:null;
            }catch(ArgumentException){return null;}
             catch(IOException){return null;}
             catch(UnauthorizedAccessException){return null;}
        }
        bool StoreSeason(CampusSeason next){
            string file=SeasonPath,temp=file+".tmp";
            try{
                string raw=JsonUtility.ToJson(next);
                File.WriteAllText(temp,raw);
                if(ReadSeason(temp)==null || File.ReadAllText(temp)!=raw)throw new IOException("Invalid season");
                if(File.Exists(file)){
                    var prior=ReadSeason(file);
                    if(prior!=null && JsonUtility.ToJson(prior)==raw)File.Delete(temp);
                    else File.Replace(temp,file,prior!=null?file+".bak":null);
                }
                else File.Move(temp,file);
                season=next;campusNotice="进度已保存";return true;
            }catch(Exception e) when(e is IOException || e is UnauthorizedAccessException){
                campusNotice="保存失败，请检查磁盘空间和写入权限";Debug.LogWarning(e.Message);return false;
            }
        }
        void EnterCampus(){
            Open(Page.Campus);campusRow=0;confirmRestore=false;campusNotice="";
            season=ReadSeason(SeasonPath);
            if(season==null){
                season=ReadSeason(SeasonPath+".bak");
                if(season!=null)campusNotice="主档不可用，已读取备份";
            }
            blockedSlot=season==null && (File.Exists(SeasonPath)||File.Exists(SeasonPath+".bak"));
            if(blockedSlot)campusNotice="存档无法读取，已保留原文件，请切换工坊档案";
            if(season!=null){activeCard=Decode(season.card);human.Dress(activeCard);}
        }
        void LeaveCampus(){
            season=null;activeCard=LoadCard(activeSlot);human.Dress(activeCard);Open(Page.Home);
        }
        void StartFixture(){
            fixtureWeek=season.week;
            fixtureRival=season.Rival;
            campusPlay=true;saveFailed=false;
            Begin(fixtureWeek!=1);
        }
        void BackToCalendar(){
            campusPlay=false;campusRow=0;Open(Page.Campus);
            if(stands!=null)stands.Stop();
        }
        CampusSeason SeasonCopy()=>JsonUtility.FromJson<CampusSeason>(JsonUtility.ToJson(season));
        bool ResolveWeek(WeekAction action,int a=0,int b=0){
            var next=SeasonCopy();
            if(!next.Finish(campusPlay?fixtureWeek:season.week,action,a,b) || !StoreSeason(next))return false;
            campusRow=0;return true;
        }
        bool CampusFinished(){
            if(singles?duel.State!=RallyState.Final:!practice.Complete)return false;
            bool enter=Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter);
            if(season.week==fixtureWeek && (!saveFailed||enter)){
                saveFailed=singles?!ResolveWeek(WeekAction.Match,duel.Score.GamesA,duel.Score.GamesB):
                    !ResolveWeek(WeekAction.Test,practice.Targets);
                return true;
            }
            if(singles && duel.Timer<.82)UpdateRally(Math.Min(.05,Time.deltaTime),0,0,false);
            else if(!saveFailed && (enter||Input.GetKeyDown(KeyCode.Escape)))BackToCalendar();
            return true;
        }
        bool Offer=>season!=null && season.week>=3 && season.week<=5 && season.sponsor==0;
        int CampusRows=>blockedSlot?1:season==null?5:season.Done?(season.pro?4:3):season.week==1?4:Offer?8:6;
        WeekAction FirstAction=>season.week==1?WeekAction.Test:WeekAction.Match;
        void CampusAction(int i){
            int end=CampusRows-1;
            if(i==end){LeaveCampus();return;}
            if(season==null){
                if(i==0)StoreSeason(CampusSeason.Create(JsonUtility.ToJson(activeCard),UnityEngine.Random.Range(0,1000000),setupInjury,setupAge,setupRetire));
                if(i==1)setupInjury=!setupInjury;
                if(i==2)setupAge=!setupAge;
                if(i==3)setupRetire=!setupRetire;
                return;
            }
            if(season.Done && season.pro && i==0){LeaveCampus();EnterTour();return;}
            if(i==end-1){
                var previous=ReadSeason(SeasonPath+".bak");
                if(previous==null){campusNotice="暂无有效备份";return;}
                if(!confirmRestore){
                    confirmRestore=true;campusNotice="再次确认恢复"+(previous.Done?"赛季末":"第 "+previous.week+" 周")+"的备份";return;
                }
                if(StoreSeason(previous)){activeCard=Decode(season.card);human.Dress(activeCard);campusRow=0;}
                confirmRestore=false;return;
            }
            confirmRestore=false;
            if(i==end-2){StoreSeason(season);return;}
            if(i>=3){
                var copy=SeasonCopy();
                if(copy.Sign(i-2)&&StoreSeason(copy))campusRow=0;
                return;
            }
            var action=i==0?FirstAction:i==1?WeekAction.Train:WeekAction.Rest;
            if(!season.Allowed(action)){campusNotice="本周无法选择此项";return;}
            if(i==0)StartFixture();else ResolveWeek(action);
        }
        float CampusX=>canvasW*.5f-652;
        float CampusY=>canvasH*.5f-400;
        Rect CampusButton(int i)=>new Rect(CampusX+30,CampusY+307+54*i,486,47);
        void CampusInput(){
            Measure();Lobby();
            if(Input.GetKeyDown(KeyCode.Escape)){if(confirmRestore){confirmRestore=false;campusNotice="";}else LeaveCampus();return;}
            int old=campusRow;
            int d=Input.GetKeyDown(KeyCode.UpArrow)?-1:Input.GetKeyDown(KeyCode.DownArrow)?1:0;
            campusRow=(campusRow+d+CampusRows)%CampusRows;
            bool click=Input.GetMouseButtonDown(0),go=Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter);
            var m=Input.mousePosition;
            if(click||(m-lastMouse).sqrMagnitude>1){
                lastMouse=m;
                for(int i=0;i<CampusRows;i++)if(CampusButton(i).Contains(new Vector2(m.x/unit,canvasH-m.y/unit))){
                    campusRow=i;go|=click;break;
                }
            }
            if(campusRow!=old){confirmRestore=false;campusNotice="";}
            if(go)CampusAction(campusRow);
        }
    }
}
