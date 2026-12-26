using UnityEngine;

namespace FeatherLine
{
    public sealed partial class CourtView
    {
        string CampusLabel(int i){
            if(i==CampusRows-1)return "返回主菜单";
            if(season==null){
                if(i==0)return "创建生涯    /    使用当前球员和装备";
                return (i==1?"伤病":i==2?"年龄衰退":"退役")+((i==1?setupInjury:i==2?setupAge:setupRetire)?"    开":"    关");
            }
            var s=season;
            if(i==CampusRows-2)return confirmRestore?"确认恢复备份":"恢复上次备份";
            if(i==CampusRows-3)return "手动保存";
            if(i==0){
                if(s.Done && s.pro)return "进入国际巡回赛";
                if(s.week==1)return "开始测试    /    "+options[9][activeCard.drill]+"    10 球";
                if(!s.CanPlay)return s.injured?"受伤休整":s.week==10?"未获选拔资格":"本周没有比赛";
                return (s.Trial && s.week!=2?"主力复选":"参赛")+"   "+CampusSeason.Names[s.Rival]+
                    "     费用 "+s.Fee+"    胜奖 "+(s.Prize+(s.sponsor==2?140:0))+"    疲劳 +24";
            }
            if(i==1)return s.Gain==0?"训练潜力已满":"专项训练    潜力 +"+s.Gain+"    费用 50    疲劳 +30";
            if(i==2)return "休息    疲劳 -"+Mathf.Min(45,s.fatigue)+(s.injured?"    伤病恢复":"");
            return i==3?"签约云弦    每周 +40":"签约迅羽    每胜一场 +140";
        }
        void CampusPanel(){
            float x=CampusX,y=CampusY;
            var s=season;
            Fill(x,y,1304,800,Solid);Glow(x,y,138,Wire,.73f);
            Fill(x+546,y+32,1,736,Hairline);
            void Line(float dx,float dy,string value,int size,Color ink){
                if(dy==748)Keys(x+dx,y+dy,490,36,value,size,ui,ink);
                else Type(x+dx,y+dy,690,36,value,size,ui,ink);
            }
            Line(30,23,"校队生涯    /    西安云川大学",30,Color.white);
            Line(30,76,"0"+(activeSlot+1)+"   "+PlayerTag+"     "+options[5][activeCard.style]+"    "+options[6][activeCard.bat]+"    "+
                options[7][activeCard.line]+"    "+(20+activeCard.tension*2)+" lb",18,Frost);
            if(s==null){
                Line(30,144,"新生报到",28,Ice);
                Line(30,195,"开季后，修改工坊档案不会改变生涯装备。",18,Color.white);
                Line(30,235,"本赛季不计算年龄衰退和退役。",17,Frost);
            }else{
                string title=s.Done?(s.pro?"获得职业资格":"赛季结束"):"第 "+s.week+" 周    "+CampusSeason.Calendar[s.week-1];
                Line(30,127,title,27,Ice);
                Line(30,174,(s.week<=2?"试训":s.starter?"主力":"替补")+"     余额 "+s.cash+"     疲劳 "+s.fatigue+" / 100     技术 "+s.skill+" / "+s.potential,19,Color.white);
                Line(30,215,s.sponsor==1?"云弦赞助    每周 +40":s.sponsor==2?"迅羽赞助    每胜一场 +140":
                    s.week<=5?"第 3 至 5 周可选择一家赞助商签约。":"赞助签约已截止",17,Cyan);
                string tip=s.Done?"最终联赛排名    第 "+s.Rank(0)+" 名":s.injured?"受伤后需要休息一周。":
                    s.injuries && s.fatigue>=55?"疲劳达到 85 有 35% 受伤风险，可选择休息。":
                    s.week==1?"命中越多，初始技术潜力越高。":
                    s.Trial?"赢球成为主力，复选周无法同时参加联赛。":
                    s.week==9?"赢得公开赛即可参加下周的职业选拔。":
                    s.League?"本周选择训练或休息将视为弃赛。":"训练提高潜力，比赛提升技术，疲劳增加消耗。";
                Line(30,254,tip,17,Coral);
            }
            for(int i=0;i<CampusRows;i++){
                Rect r=CampusButton(i);bool hot=campusRow==i;
                bool disabled=s!=null && !s.Done && s.week>1 && i<2 && !s.Allowed(i==0?FirstAction:WeekAction.Train);
                Edge(r.x,r.y,r.width,r.height,hot);
                Type(r.x+17,r.y,r.width-34,r.height,CampusLabel(i),18,ui,hot?Ice:disabled?Frost:Color.white);
            }
            Line(30,748,campusNotice==""?"↑ ↓ 选择     Enter 确认     Esc 返回":campusNotice,17,Cyan);
            Line(580,23,"赛程与周报",26,Color.white);
            Line(1112,23,"2027   /   秋季",18,Cyan);
            for(int i=0;i<CampusSeason.Weeks;i++){
                float top=78+i*43;
                bool now=(s?.week??1)==i+1,played=s!=null && i+1<s.week;
                if(now)Fill(x+572,y+top,702,37,CompletedCell);
                string date=new System.DateTime(2027,9,6).AddDays(i*7).ToString("MM.dd");
                Line(584,top,date,17,now?Ice:Frost);
                string plan=CampusSeason.Calendar[i];
                if(now && s!=null && s.CanPlay)
                    plan+=(s.Trial && s.week!=2?"    主力复选":"")+"    /    "+CampusSeason.Schools[s.Rival]+"  "+CampusSeason.Names[s.Rival];
                Line(668,top,played?s.reports[i]:plan,18,now?Ice:Color.white);
                if(played)Line(1200,top,s.balance[i].ToString("+0;-0;0"),17,s.balance[i]<0?Coral:Cyan);
            }
            Fill(x+580,y+519,690,1,Hairline);
            Line(580,540,"高校联赛",24,Color.white);
            Line(810,540,"胜场积 3 分，同分并列    /    交手胜负",17,Frost);
            for(int row=0;row<4;row++){
                int i=row;
                if(s!=null){
                    int index=0;
                    for(int rank=1;rank<=4;rank++)for(int team=0;team<4;team++)
                        if(s.Rank(team)==rank && index++==row)i=team;
                }
                float top=592+row*44;
                Color ink=i==0?Ice:Color.white;
                Line(583,top,"0"+(s?.Rank(i)??1),18,ink);
                Line(635,top,CampusSeason.Schools[i],18,ink);
                Line(811,top,i==0?PlayerTag:CampusSeason.Names[i],17,ink);
                Line(1009,top,(s?.points[i]??0)+" 分",18,ink);
                if(i!=0)Line(1120,top,(s?.wins[i]??0)+" 胜    "+(s?.losses[i]??0)+" 负",17,Frost);
            }
        }
    }
}
