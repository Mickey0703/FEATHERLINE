using UnityEngine;
namespace FeatherLine {
 public sealed partial class CourtView {
    int chart;
    Singles chartMatch;
    int chartRound;
    void CycleStats(){
        if(chartMatch!=duel || chartRound!=duel.Round){chartMatch=duel;chartRound=duel.Round;chart=0;}
        if(!viewing && duel.State==RallyState.Final && duel.Show==Segment.Live && Input.GetKeyDown(KeyCode.Tab))
            chart=(chart+1)%3;
    }
    void CourtCharts(float x,float y){
        bool heat=chart==2;
        const float width=264,height=342;
        string kind=heat?"跑位热力图":"落点分布";
        Type(x,y,836,36,kind,20,ui,Ice,TextAnchor.MiddleCenter);
        for(int side=0;side<2;side++){
            float l=x+77+side*418,top=y+53;
            Fill(l,top,width,height,new Color32(9,67,69,255));
            if(heat){
                var bins=duel.Film.PositionTime;
                double total=0,max=0;
                for(int k=0;k<20;k++){total+=bins[side,k];max=System.Math.Max(max,bins[side,k]);}
                for(int k=0;k<20;k++){
                    float cx=l+k%4*66,cy=top+k/4*68.4f;
                    float q=max>0?(float)(bins[side,k]/max):0;
                    Fill(cx+1,cy+1,64,66,Color.Lerp(new Color32(8,43,63,255),new Color32(90,220,209,255),q));
                    Type(cx,cy,66,68,total>0?(bins[side,k]/total).ToString("0%"):"–",16,codeFont,q>.55f?Panel:Ivory,TextAnchor.MiddleCenter);
                }
            }
            Fill(l,top,width,2,Frost);Fill(l,top+height,width,2,Frost);
            Fill(l,top,2,height,Frost);Fill(l+width,top,2,height,Frost);
            if(!heat){
                Fill(l,top+241,width,1,Frost);Fill(l+131,top,1,241,Frost);
                for(int i=0;i<duel.Film.Total;i++){
                    var point=duel.Film.Get(i);
                    if(point.hitterA!=(side==0) || (point.finish!=Finish.Winner && point.finish!=Finish.Out))continue;
                    var pos=point.landing;
                    float u=l+width*(.5f+(float)pos.X/5.18f),v=top+height*(1-(float)pos.Z/6.7f);
                    if(u<l-18 || u>l+width+18 || v<top-18 || v>top+height+18)continue;
                    Fill(u-5,v-5,10,10,Panel,45);
                    Fill(u-3.5f,v-3.5f,7,7,point.finish==Finish.Out?Hot:Wire,45);
                }
            }
        }
        Type(x,y+411,836,39,heat?"各区停留时间占比    ·    上方为网前，场外步法计入邻近区域":"黄点为制胜分，红点为出界球    ·    上方为对方底线",17,ui,Frost,TextAnchor.MiddleCenter);
    }
 }
}
