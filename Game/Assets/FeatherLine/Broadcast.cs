using UnityEngine;
using UnityEngine.UI;

namespace FeatherLine {
 public sealed partial class CourtView {
    static Color Cyan=>Ice;
    static readonly Color Hot=new Color32(255,83,83,255), Glass=new Color32(10,16,27,244);
    Font displayFont,codeFont;
    Texture2D flags,angleMask,serveMark,headerEnd,liveGradient;
    float opened,selectedAt;
    int paintedSelection=-1;
    void GraphicsKit(){
        displayFont=Resources.Load<Font>("Type/BarlowCondensed-ExtraBoldItalic");
        codeFont=Resources.Load<Font>("Type/BarlowSemiCondensed-SemiBold");
        flags=Resources.Load<Texture2D>("TourFlags");
        // Both diagonals advance 32 canvas units across the two rows.
        var angle=new Color32[128*384];
        for(int j=0;j<384;j++)for(int i=0;i<128;i++)
            angle[j*128+i]=new Color(1,1,1,Mathf.Clamp01(.5f+(j/3f-i)*.45f));
        angleMask=SurfaceMap(128,384,angle);
        var mark=new Color32[64*96];
        float slope=32/(2*RowHeight);
        float halfMark=(64-96*slope)*.5f;
        for(int j=0;j<96;j++)for(int i=0;i<64;i++)
            mark[j*64+i]=new Color(1,1,1,Mathf.Clamp01(.5f+(halfMark-Mathf.Abs(i-halfMark-j*slope))*.44f));
        serveMark=SurfaceMap(64,96,mark);
        var end=new Color32[48*128];
        for(int j=0;j<128;j++)for(int i=0;i<48;i++)
            end[j*48+i]=new Color(1,1,1,Mathf.Clamp01(.5f+(47-j*3/8f-i)*.45f));
        headerEnd=SurfaceMap(48,128,end);
        var gradient=new Color32[128];
        for(int i=0;i<128;i++)
            gradient[i]=Color.Lerp(new Color32(20,181,230,255),new Color32(107,231,252,255),i/127f);
        liveGradient=SurfaceMap(128,1,gradient);
    }
    void AssociationFlag(float x,float y,int index){
        var flag=Block<RawImage>(x,y,34,25.5f,Color.white);
        flag.texture=flags;
        // Inset the sampled rectangle to keep the mipmaps inside each flag.
        flag.uvRect=new Rect((index%4*256+4)/1024f,(index<4?291:35)/512f,248/1024f,186/512f);
    }
    void Type(float x,float y,float width,float height,string value,int px,Font font,Color tint,
              TextAnchor align=TextAnchor.MiddleLeft,bool headline=false){
        var e=Block<Text>(x,y,width,height,tint);
        e.lineSpacing=1;e.font=headline && font==ui?chineseTitle:font;e.fontStyle=FontStyle.Normal;
        e.fontSize=Mathf.RoundToInt(px*unit);e.alignment=align;
        e.horizontalOverflow=HorizontalWrapMode.Overflow;e.verticalOverflow=VerticalWrapMode.Overflow;
        e.text=value;
    }
    static readonly Color CompletedCell=new Color32(26,35,52,255);
    static readonly Color LiveCell=new Color32(43,73,98,255);
    static readonly Color GameGold=new Color32(255,222,57,255);
    static Color ScoreColor(int own,int other,bool complete){
        return complete && own>other ? GameGold : Color.white;
    }
    const int NameSize=29;
    const float TeamStripWidth=5;
    float NameWidth(string text,int size=NameSize,Font font=null){
        if(font==null)font=brand;
        int px=Mathf.Max(1,Mathf.RoundToInt(size*unit));
        font.RequestCharactersInTexture(text,px,FontStyle.Normal);
        float width=0;
        foreach(char c in text)
            width+=font.GetCharacterInfo(c,out var glyph,px,FontStyle.Normal)?glyph.advance:px;
        return Mathf.Ceil(width/unit)+4;
    }
    float ScoreNameWidth(string other)=>Mathf.Max(NameWidth(PlayerTag),NameWidth(other));
    Color TeamColor(int row)=>row==0?KitColors[Look.kit]:remoteCard!=null?KitColors[remoteCard.kit]:KitColors[opponent.KitIndex];
    string visiblePoint="",targetPoint="";
    float pointStart,pointFrom,pointReveal,pointSlide;
    Singles pointDuel;
    int pointRound;
    const float RowHeight=44,LabelHeight=32;
    float BoardShift=>pointReveal*LabelHeight;
    void KeyPoint(float x,ref float y,string label,bool exhibition){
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
        float h=BoardShift;
        float cap=Mathf.Max(142,NameWidth(visiblePoint,21,codeFont)+40);
        float top=y-h;
        var panel=new Color32(3,30,83,252);
        Fill(x,top,cap,h,panel);Art(headerEnd,x+cap,top,12,h,panel);
        Fill(x,top,TeamStripWidth,h,Ice);
        paintAlpha=old*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.53f,.98f,pointReveal))*
            (opening && pointFrom>.98f?.5f+.5f*pointSlide:1);
        Type(x+16+(opening?10*(1-pointSlide):0),y-LabelHeight,cap-15,LabelHeight,visiblePoint,21,codeFont,new Color32(94,223,255,255));
        paintAlpha=old;
    }
    bool pointExhibition;
    void ScoreGraphic(float x,float y,int a,int b,int server,bool exhibition,float pulse){
        int previous=exhibition?0:duel.PreviousGames;
        bool lastComplete=exhibition?a==21:duel.Score.GameOver;
        string other=exhibition?"LIN":FriendTag;
        bool ranked=touring && !exhibition;
        float nearWidth=NameWidth(PlayerTag),farWidth=NameWidth(other);
        float column=x+65+Mathf.Max(nearWidth,farWidth)+(ranked?40:0)+70;
        const float widthLive=60;
        float right=column+previous*54+widthLive;
        KeyPoint(x,ref y,exhibition?(a==20?"GAME POINT":""):duel.Score.Banner,exhibition);
        Color navy=new Color32(1,14,53,251),blue=new Color32(4,37,96,255);
        Fill(x,y,right-x,2*RowHeight,navy);
        Fill(x,y,column-x-32,2*RowHeight,blue);
        Art(angleMask,column-32,y,32,2*RowHeight,blue);
        for(int i=0;i<2;i++){
            float top=y+RowHeight*i;
            Fill(x,top,TeamStripWidth,RowHeight,TeamColor(i));
            AssociationFlag(x+18,top+(RowHeight-25.5f)/2,ranked?(i==0?nearId:farId):0);
            float width=i==0?nearWidth:farWidth;
            Type(x+64,top-1,width,RowHeight,i==0?PlayerTag:other,NameSize,brand,Color.white);
            if(ranked)Type(x+68+width,top,40,RowHeight,i==0?nearRank:farRank,22,codeFont,new Color32(206,229,251,255));
            if(!lastComplete && server==i)Art(serveMark,column-25-i*16,top+(RowHeight-24)/2,16,24,Wire);
        }
        // One column per finished game; the cyan column is always the current score.
        for(int game=0;game<previous;game++){
            var score=duel.Games[game];
            for(int row=0;row<2;row++){
                int own=row==0?score.A:score.B,opp=row==0?score.B:score.A;
                Type(column,y+row*RowHeight,54,RowHeight,own.ToString(),29,brand,own>opp?Wire:new Color32(177,196,226,255),TextAnchor.MiddleCenter);
            }
            column+=54;
        }
        Art(liveGradient,column,y,widthLive,2*RowHeight,Color.white);
        for(int row=0;row<2;row++){
            int value=row==0?a:b;
            const int size=34;
            Color ink=navy;
            float top=y+row*RowHeight;
            if(!exhibition && (row==0)==duel.WonA && pulse<1 && value>0){
                float enter=Response(pulse/.60f,.22f,.84f,.24f,1.24f);
                float fade=Response(pulse/.32f);
                float flash=Mathf.Sin(Mathf.PI*pulse);
                Fill(column,top+1,widthLive,RowHeight-2,Alpha(Color.white,.36f*flash));
                Type(column,top-1+12*fade,widthLive,RowHeight,(value-1).ToString(),size,brand,Alpha(ink,1-fade),TextAnchor.MiddleCenter);
                Type(column,top-1-15*(1-enter),widthLive,RowHeight,value.ToString(),size+Mathf.RoundToInt(4*flash),brand,
                    Alpha(ink,fade),TextAnchor.MiddleCenter);
            }else Type(column,top-1,widthLive,RowHeight,value.ToString(),size,brand,ink,TextAnchor.MiddleCenter);
        }
        Fill(x+5,y+RowHeight-.5f,column-x-5,1,new Color32(164,217,253,120));
        Fill(column,y+RowHeight-.5f,widthLive,1,new Color32(41,76,118,105));
    }
    void FinishedPair(float center,float y,int a,int b){
        Fill(center-59,y,118,38,CompletedCell);
        Type(center-55,y,36,38,a.ToString(),25,brand,ScoreColor(a,b,true),TextAnchor.MiddleCenter);
        Type(center-18,y,36,38,"-",21,brand,Frost,TextAnchor.MiddleCenter);
        Type(center+19,y,36,38,b.ToString(),25,brand,ScoreColor(b,a,true),TextAnchor.MiddleCenter);
    }
 }
}
