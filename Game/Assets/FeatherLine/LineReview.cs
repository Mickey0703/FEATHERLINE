using UnityEngine;
using UnityEngine.UI;

namespace FeatherLine {
 public sealed partial class CourtView {
    Material lineMaterial;
    Singles reviewMatch;
    int reviewPoint;
    float reviewStart;
    Flight reviewed;
    float clearance;
    bool sideLine;

    void LineReview(){
        if(duel.State==RallyState.Play || duel.State==RallyState.Serve){
            reviewed=null;return;
        }
        // Once per scored point, even if a peer resends the whole flight.
        if(reviewMatch!=duel || reviewPoint!=duel.Points){
            reviewMatch=duel;reviewPoint=duel.Points;reviewed=null;
            if(duel.Reason!=Finish.Winner && duel.Reason!=Finish.Out)return;
            Flight f=duel.Home.Path;
            if(f==null || f.Result==Verdict.Net)return;
            V3 p=f.Last.P;
            if((duel.LastA?p.Z:-p.Z)<=0)return;
            double dx=Flight.HalfWidth-System.Math.Abs(p.X),dz=Flight.End-System.Math.Abs(p.Z);
            sideLine=dx<dz;
            clearance=(float)System.Math.Min(dx,dz);
            if(Mathf.Abs(clearance)>.20f)return;
            reviewed=f;reviewStart=NowUI;
        }
        float age=NowUI-reviewStart;
        if(reviewed==null || age>=1.52f)return;
        if(lineMaterial==null)lineMaterial=new Material(Resources.Load<Shader>("LineReview"));
        // Both the path and the court are in the local viewer's coordinates.
        // Follow the final 160 ms from above, then close in on the deciding line.
        var end=reviewed.Last;
        float phase=Mathf.Clamp01((age-.06f)/.60f);
        float zoom=quiet?0:Mathf.SmoothStep(0,1,(age-.35f)/.45f);
        var head=reviewed.At(end.Time-.16*(1-phase)).P;
        var tail=reviewed.At(end.Time-.16).P;
        Vector2 hit=new Vector2((float)end.P.X,(float)end.P.Z);
        Vector2 start=new Vector2((float)tail.X,(float)tail.Z);
        Vector2 ball=new Vector2((float)head.X,(float)head.Z);
        Vector2 axis=sideLine?new Vector2(Mathf.Sign(hit.x),0):new Vector2(0,Mathf.Sign(hit.y));
        Vector2 center=Vector2.Lerp((start+hit)*.5f,hit+axis*(clearance*.46f-.008f),zoom);
        float width=Mathf.Lerp(Mathf.Max(1.6f,(hit-start).magnitude*2.25f),.92f,zoom);
        float impact=Mathf.Clamp01((age-.66f)/.30f);
        lineMaterial.SetVector("_View",new Vector4(center.x,center.y,width,impact));
        lineMaterial.SetVector("_Track",new Vector4(start.x,start.y,ball.x,ball.y));
        lineMaterial.SetVector("_Call",new Vector4((float)Flight.HalfWidth,(float)Flight.End,duel.Reason==Finish.Out?1:0,phase));
        const float w=336,h=189;
        float x=canvasW-w-26,y=canvasH-h-68;
        paintAlpha=quiet?1:Mathf.Clamp01(Mathf.Min(age/.10f,(1.52f-age)/.16f));
        Fill(x-2,y-40,w+4,h+42,Glass);
        Fill(x,y-38,4,38,Ice);
        Type(x+15,y-38,156,38,"LINE REVIEW",21,codeFont,Ivory);
        var image=Block<RawImage>(x,y,w,h,Color.white);
        image.texture=Texture2D.whiteTexture;image.material=lineMaterial;
        if(phase>=1){
            bool outside=duel.Reason==Finish.Out;
            int mm=Mathf.RoundToInt(Mathf.Abs(clearance)*1000);
            string label=!outside && clearance<=.04f?"ON LINE":(outside?"OUT":"IN")+"   "+(mm==0?"<1":mm.ToString())+" mm";
            Type(x+w-169,y-38,156,38,label,21,codeFont,outside?Coral:Ice,TextAnchor.MiddleRight);
        }
        paintAlpha=1;
    }
 }
}
