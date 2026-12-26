using UnityEngine;
namespace FeatherLine {
 public sealed partial class CourtView {
    Flight timedShot;
    float speedAt;
    int lastSpeed;
    bool speedHome;
    void SpeedHud(){
        if(duel.State==RallyState.Serve){lastSpeed=0;timedShot=null;return;}
        var hitter=duel.LastA?duel.Home:duel.Away;
        if(hitter.Path!=timedShot && duel.State==RallyState.Play){
            timedShot=hitter.Path;
            int kmh=Singles.SmashSpeed(hitter,timedShot,duel.Service);
            if(kmh>0){lastSpeed=kmh;speedAt=NowUI;speedHome=duel.LastA;}
        }
        float t=NowUI-speedAt;
        if(!speedReadout || lastSpeed==0 || t>1.6f)return;
        paintAlpha=quiet?1:Mathf.Clamp01(Mathf.Min(t/.1f,(1.6f-t)/.22f));
        float x=26-(quiet?0:18*(1-paintAlpha)),y=54+2*RowHeight+BoardShift;
        Fill(x,y,188,82,new Color32(2,17,48,238));Fill(x,y,5,82,TeamColor(speedHome?0:1));
        Type(x+16,y+2,159,29,speedHome?PlayerTag:FriendTag,18,codeFont,Ice);
        Type(x+15,y+22,90,55,lastSpeed.ToString(),44,brand,Ivory);
        Type(x+104,y+37,75,34,"km/h",21,codeFont,Frost);
        paintAlpha=1;
    }
    void StatsBoard(bool final,float alpha){
        if(alpha<=0)return;
        paintAlpha=alpha;
        var s=duel.Score;
        var data=final?duel.AllStats:duel.GameStats;
        var a=data.A;var b=data.B;
        float w=836,h=final?730:670,x=(canvasW-w)/2,y=(canvasH-h)/2+24*(1-alpha);
        Fill(0,0,canvasW,canvasH,new Color(0,.02f,.055f,.48f));
        Fill(x,y,w,h,new Color32(4,15,38,247));Fill(x,y,w,3,Ice);
        string title=final?(s.GamesA==2?PlayerTag:FriendTag)+" 获胜":duel.State==RallyState.Interval?(duel.DeciderBreak?"决胜局间歇 · 交换场地":"局中间歇"):"本局结束 · 交换场地";
        Type(x+25,y+9,520,48,title,26,ui,Ivory);
        Type(x+535,y+9,275,48,final?"全场技术统计":"第 "+duel.Number+" 局     00:"+duel.Remaining.ToString("00"),22,ui,Ice,TextAnchor.MiddleRight);
        Fill(x+22,y+65,w-44,78,CompletedCell);
        for(int i=0;i<2;i++){
            float left=x+(i==0?22:w-27);
            Fill(left,y+65,5,78,TeamColor(i));
            Type(x+(i==0?42:w-294),y+65,252,78,i==0?PlayerTag:FriendTag,32,brand,Ivory,i==0?TextAnchor.MiddleLeft:TextAnchor.MiddleRight);
        }
        int games=duel.Number;
        for(int j=0;j<games;j++){
            bool done=j<duel.Games.Count;
            int home=done?duel.Games[j].A:s.A,away=done?duel.Games[j].B:s.B;
            float cx=x+w/2+(j-(games-1)*.5f)*95;
            Type(cx-47,y+67,94,30,"第 "+(j+1)+" 局",14,ui,Frost,TextAnchor.MiddleCenter);
            Type(cx-46,y+91,38,43,home.ToString(),25,brand,ScoreColor(home,away,done),TextAnchor.MiddleRight);
            Type(cx-8,y+91,16,43,"–",20,codeFont,Frost,TextAnchor.MiddleCenter);
            Type(cx+8,y+91,38,43,away.ToString(),25,brand,ScoreColor(away,home,done));
        }
        float top=y+161;
        if(final && chart!=0)CourtCharts(x,top);
        else {
        void Row(string label,string l,string r,float fraction=-1){
            Type(x+28,top,152,36,l,21,codeFont,Ivory,TextAnchor.MiddleCenter);
            Type(x+284,top,268,36,label,17,ui,Frost,TextAnchor.MiddleCenter);
            Type(x+w-180,top,152,36,r,21,codeFont,Ivory,TextAnchor.MiddleCenter);
            if(fraction>=0){
                Fill(x+182,top+16,97,4,LiveCell);Fill(x+w-279,top+16,97,4,LiveCell);
                Fill(x+279-97*fraction,top+16,97*fraction,4,Ice);
                Fill(x+w-279,top+16,97*(1-fraction),4,Ice);
            }
            top+=37;
        }
        void Pair(string label,int l,int r){
            Row(label,l.ToString(),r.ToString(),l+r==0?-1:(float)l/(l+r));
        }
        Pair(final?"总得分":"本局得分",final?duel.TotalA:s.A,final?duel.TotalB:s.B);
        Pair("制胜分",a.Winners,b.Winners);
        Row("制胜分   前场 / 中场 / 后场",a.Front+" / "+a.Middle+" / "+a.Rear,b.Front+" / "+b.Middle+" / "+b.Rear);
        Pair("受迫失误",a.Forced,b.Forced);
        Pair("非受迫失误",a.Unforced,b.Unforced);
        Pair("杀球次数",a.Smashes,b.Smashes);
        Row("最高杀速   km/h",a.Smashes==0?"–":a.Peak.ToString(),b.Smashes==0?"–":b.Peak.ToString());
        Row("平均杀速   km/h",a.Smashes==0?"–":a.Average.ToString(),b.Smashes==0?"–":b.Average.ToString());
        Row("跑动距离   m",a.Metres.ToString("F1"),b.Metres.ToString("F1"));
        Row("本局局点兑现",s.Conversion(true,false),s.Conversion(false,false));
        if(final)Row("全场局点兑现",s.Conversion(true,true),s.Conversion(false,true));
        Fill(x+26,top+5,w-52,1,Hairline);
        string summary="最长回合  "+data.Longest+" 拍       平均每分  "+((double)data.Shots/System.Math.Max(1,data.Rallies)).ToString("F1")+" 拍";
        if(final && !duel.Friends && !watching)summary+="       诱导误判  "+duel.Brain.WrongSteps+" 次";
        Type(x,top+10,w,42,summary,18,ui,Ice,TextAnchor.MiddleCenter);
        }
        if(final){
            string hints=duel.Friends?"":watching?"V 逐分回放":"C 教练建议      V 逐分回放";
            if(!duel.ReadyHome && duel.Film.Highlight(-1,1)>=0)hints+="      G 精彩回放";
            Keys(x,y+h-105,w,38,"Tab "+(chart==0?"落点分布":chart==1?"跑位热力图":"技术统计")+"      "+hints,18,ui,Frost,TextAnchor.MiddleCenter);
        }else Fill(x,y+h-4,w*Mathf.Clamp01(1-(float)(duel.Timer-Singles.BreakIntro)/duel.BreakSeconds),4,Mint);
        string prompt=final?(touring?(saveFailed?"保存失败，按 Enter 重试":"Enter 返回巡回赛"):campusPlay?CampusPrompt:duel.Friends?(duel.ReadyHome?"等待好友     Esc 退出":"Enter 再来一场     Esc 退出"):"Enter 再来一场     F1 训练     Esc 主菜单"):duel.Friends && duel.ReadyHome?"等待好友":"Enter 提前继续";
        Keys(x,y+h-60,w,40,prompt,19,ui,Ivory,TextAnchor.MiddleCenter);
        paintAlpha=1;
    }
 }
}
