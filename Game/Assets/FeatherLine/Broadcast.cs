using UnityEngine;
using UnityEngine.UI;

namespace FeatherLine {
 public sealed partial class CourtView {
    static Color Cyan=>Ice;
    static readonly Color Hot=new Color32(255,83,83,255), Glass=new Color32(10,16,27,244);
    Font displayFont,codeFont;
    Texture2D serveDot,notch;
    float opened,selectedAt;
    int paintedSelection=-1;
    void GraphicsKit(){
        displayFont=Resources.Load<Font>("Type/BarlowCondensed-ExtraBoldItalic");
        codeFont=Resources.Load<Font>("Type/BarlowSemiCondensed-SemiBold");
        serveDot=new Texture2D(64,64,TextureFormat.RGBA32,true);
        notch=new Texture2D(256,64,TextureFormat.RGBA32,true);
        for(int y=0;y<64;y++)for(int x=0;x<64;x++){
            float r=Vector2.Distance(new Vector2(x,y),new Vector2(31.5f,31.5f));
            serveDot.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(30-r)));
        }
        for(int y=0;y<64;y++)for(int x=0;x<256;x++)
            notch.SetPixel(x,y,x-y>239?Color.clear:Color.white);
        serveDot.Apply(true,true);notch.Apply(true,true);
    }
    void Type(float x,float y,float width,float height,string value,int px,Font font,Color tint,
              TextAnchor align=TextAnchor.MiddleLeft,bool headline=false){
        var e=Block<Text>(x,y,width,height,tint);
        e.lineSpacing=1;e.font=headline && font==ui?chineseTitle:font;e.fontStyle=FontStyle.Normal;
        e.fontSize=Mathf.RoundToInt(px*unit);e.alignment=align;
        e.horizontalOverflow=HorizontalWrapMode.Overflow;e.verticalOverflow=VerticalWrapMode.Overflow;
        e.text=value;
    }
    void Slice(float x,float y,float width,float height,Color tint){
        Block<RawImage>(x,y,width,height,tint).texture=notch;
    }
    static readonly Color CompletedCell=new Color32(26,35,52,255);
    static readonly Color LiveCell=new Color32(43,73,98,255);
    static readonly Color GameGold=new Color32(255,222,57,255);
    static Color ScoreColor(int own,int other,bool complete){
        return complete && own>other ? GameGold : Color.white;
    }
    const int NameSize=29;
    float NameWidth(string text,int size=NameSize){
        int px=Mathf.Max(1,Mathf.RoundToInt(size*unit));
        brand.RequestCharactersInTexture(text,px,FontStyle.Normal);
        float width=0;
        foreach(char c in text)
            width+=brand.GetCharacterInfo(c,out var glyph,px,FontStyle.Normal)?glyph.advance:px;
        return Mathf.Ceil(width/unit)+4;
    }
    float ScoreNameWidth(string other)=>Mathf.Max(NameWidth(PlayerTag),NameWidth(other));
    Color TeamColor(int row)=>row==0?KitColors[Look.kit]:remoteCard!=null?KitColors[remoteCard.kit]:Hot;
    string visiblePoint="",targetPoint="";
    float pointStart,pointFrom,pointReveal,pointSlide;
    Singles pointDuel;
    int pointRound;
    float BoardShift=>pointReveal*35;
    void KeyPoint(float x,ref float y,float width,string label,bool exhibition){
        if(pointDuel!=duel || pointRound!=duel.Round || pointExhibition!=exhibition){
            pointDuel=duel;pointRound=duel.Round;pointExhibition=exhibition;
            visiblePoint=targetPoint="";pointReveal=pointFrom=0;
        }
        if(label!=targetPoint){
            pointStart=NowUI;pointFrom=pointReveal;targetPoint=label;
            if(label!="")visiblePoint=label;
        }
        bool opening=targetPoint!="";
        float phase=quiet?1:Mathf.Clamp01((NowUI-pointStart)/(opening?.28f:.21f));
        pointSlide=quiet?1:Response(phase,.19f,.84f,.26f,1);
        pointReveal=Mathf.Lerp(pointFrom,opening?1:0,pointSlide);
        if(pointReveal<=.001f || visiblePoint=="")return;
        float old=paintAlpha;
        y+=BoardShift;
        float h=33*pointReveal;
        float cap=Mathf.Min(width-5,Mathf.Max(181,NameWidth(visiblePoint,22)+55));
        float top=y-h;
        Slice(x,top,cap,h,new Color32(7,38,81,250));
        Fill(x,top,4,h,Ice);
        paintAlpha=old*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.53f,.98f,pointReveal))*
            (opening && pointFrom>.98f?.5f+.5f*pointSlide:1);
        Type(x+16+(opening?10*(1-pointSlide):0),y-34,cap-29,34,visiblePoint,22,brand,Ice);
        paintAlpha=old;
    }
    bool pointExhibition;
    void ScoreGraphic(float x,float y,int a,int b,int server,bool exhibition,float pulse){
        int previous=exhibition?0:duel.PreviousGames;
        bool lastComplete=exhibition?a==21:duel.Score.GameOver;
        string other=exhibition?"LIN":FriendTag;
        float nameWidth=ScoreNameWidth(other);
        float country=x+22+nameWidth+13;
        float column=country+103;
        float right=column+previous*54+68;
        KeyPoint(x,ref y,right-x,exhibition?(a==20?"GAME POINT":""):duel.Score.Banner,exhibition);
        Fill(x,y,right-x,96,new Color32(5,24,59,249));
        for(int i=0;i<2;i++){
            float top=y+48*i;
            Fill(x,top,6,48,TeamColor(i));
            Type(x+22,top-1,nameWidth,48,i==0?PlayerTag:other,NameSize,brand,Color.white);
            Type(country,top,63,48,touring && !exhibition?WorldTour.Countries[i==0?nearId:farId]:"CHN",24,codeFont,Color.white);
            Fill(country+76,top+14,8,20,!lastComplete && server==i?Wire:Color.clear,-18);
        }
        for(int j=0;j<=previous;j++){
            bool last=j==previous,complete=!last||lastComplete;
            float width=last?68:54;
            int home=last?a:duel.Games[j].A,away=last?b:duel.Games[j].B;
            Fill(column+1,y,width-1,96,complete?new Color32(4,16,44,252):new Color32(161,236,249,255));
            for(int row=0;row<2;row++){
                int value=row==0?home:away;
                int size=complete?30:34;
                Color ink=complete?ScoreColor(value,row==0?away:home,true):new Color32(5,20,52,255);
                float top=y+row*48;
                if(!exhibition && last && (row==0)==duel.WonA && pulse<1){
                    // The outgoing digit drops as the new digit lands above a travelling highlight.
                    float enter=Response(pulse/.60f,.22f,.84f,.24f,1.24f);
                    float fade=Response(pulse/.32f);
                    float flash=Mathf.Sin(Mathf.PI*pulse);
                    Fill(column+1,top+1,width-2,46,Alpha(GameGold,.21f*flash));
                    Type(column,top-1+12*fade,width,48,(value-1).ToString(),size,brand,Alpha(ink,1-fade),TextAnchor.MiddleCenter);
                    Type(column,top-1-15*(1-enter),width,48,value.ToString(),size+Mathf.RoundToInt(6*flash),brand,
                        Alpha(Color.Lerp(ink,new Color32(21,74,108,255),flash),fade),TextAnchor.MiddleCenter);
                    float sweep=Response(pulse,.24f,.04f,.17f,1);
                    Fill(column+2+(width-4)*sweep*sweep,top+44,(width-4)*2*sweep*(1-sweep),3,Alpha(GameGold,flash),-4);
                    for(int k=0;k<3;k++)
                        Fill(column+width+3+k*6+12*sweep,top+24-(k+1)*8*sweep,3,6+6*flash,Alpha(GameGold,flash*(1-.26f*k)),28);
                }else Type(column,top-1,width,48,value.ToString(),size,brand,ink,TextAnchor.MiddleCenter);
            }
            column+=width;
        }
        Fill(x+7,y+47.5f,right-x-7,1,new Color32(118,149,178,127));
        if(exhibition)Fill(right-68,y+45,68*pulse,3,Wire);
    }
    void FinishedPair(float center,float y,int a,int b){
        Fill(center-59,y,118,38,CompletedCell);
        Type(center-55,y,36,38,a.ToString(),25,brand,ScoreColor(a,b,true),TextAnchor.MiddleCenter);
        Type(center-18,y,36,38,"-",21,brand,Frost,TextAnchor.MiddleCenter);
        Type(center+19,y,36,38,b.ToString(),25,brand,ScoreColor(b,a,true),TextAnchor.MiddleCenter);
    }
 }
}
