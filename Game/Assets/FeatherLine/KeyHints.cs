using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace FeatherLine {
 public sealed partial class CourtView {
    // Only control legends opt in. Rankings, scores, player names and speeds stay plain.
    static readonly Regex KeyPattern=new Regex(@"(?<![a-zA-Z0-9])(Page Up|Page Down|Enter|Esc|ESC|Ctrl|Alt|Shift|Delete|Space|Tab|F[1-9]|[A-Z]|[1-7](?= (?:定点|四角|随机|后场|网前|长短|边线|自由|专项|高远|放短|杀球)|–)|[↑↓←→]|空格|左键|右键)(?![a-zA-Z0-9])");
    readonly Dictionary<string,string[]> keyRuns=new Dictionary<string,string[]>();
    readonly Dictionary<int,Texture2D> caps=new Dictionary<int,Texture2D>();
    // Filter the signed distance to the edge at texture resolution. Transparent
    // centres let the same legend sit on both court footage and menu panels.
    Texture2D KeyShape(int aspect,int mouse){
        int id=mouse==0?aspect:-mouse;
        if(caps.TryGetValue(id,out var texture))return texture;
        int w=mouse==0?aspect*8:44;
        float r=mouse==0?10:21;
        var pixels=new Color32[w*64];
        for(int i=0;i<pixels.Length;i++){
            float x=i%w+.5f-w*.5f,y=i/w+.5f-32;
            float u=Mathf.Abs(x)-w*.5f+r+1,v=Mathf.Abs(y)-31+r;
            float d=new Vector2(Mathf.Max(u,0),Mathf.Max(v,0)).magnitude+Mathf.Min(0,Mathf.Max(u,v))-r;
            float ink=Mathf.Clamp01(.5f-d)*Mathf.Clamp01(d+4);
            if(mouse!=0 && d<0){
                bool selected=mouse==1?x<0:x>0;
                if(Mathf.Abs(y-4)<1.6f || y>4 && Mathf.Abs(x)<1.45f)ink=1;
                if(selected && y>7 && Mathf.Abs(x)>3)ink=Mathf.Max(ink,Mathf.Clamp01(-d-4.5f));
                if(Mathf.Abs(x)<3 && y>10 && y<20)ink=0;
                if(Mathf.Abs(x)<1.4f && y>11 && y<19)ink=1;
            }
            pixels[i]=new Color(1,1,1,ink);
        }
        return caps[id]=SurfaceMap(w,64,pixels);
    }
    void KeyWords(float x,float y,float w,string value,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft){
        Keys(x,y,w,size*1.6f,value,size,ui,color,align);
    }
    void Keys(float x,float y,float w,float h,string value,int size,Font font,Color tint,TextAnchor align=TextAnchor.MiddleLeft){
        if(string.IsNullOrEmpty(value))return;
        if(!keyRuns.TryGetValue(value,out var parts)){
            if(keyRuns.Count>128)keyRuns.Clear();
            parts=KeyPattern.Split(value.Replace("WASD","W A S D").Replace("[ B ]","B"));
            keyRuns[value]=parts;
        }
        if(parts.Length==1){Type(x,y,w,h,value,size,font,tint,align);return;}
        float Width(int i,int px){
            if(parts[i]=="")return 0;
            if(parts[i]=="左键" || parts[i]=="右键")return px*1.52f;
            if(i%2==0)return Mathf.Max(0,NameWidth(parts[i],px,font)-4);
            return Mathf.Max(px*1.44f,NameWidth(parts[i],px-1,ui)+px*.52f)+4;
        }
        float width;
        do{
            width=0;
            for(int i=0;i<parts.Length;i++)width+=Width(i,size);
            if(width<=w || size<=12)break;
            size--;
        }while(true);
        if(align==TextAnchor.MiddleCenter)x+=(w-width)*.5f;
        if(align==TextAnchor.MiddleRight)x+=w-width;
        for(int i=0;i<parts.Length;i++){
            string part=parts[i];if(part=="")continue;
            float span=Width(i,size);
            if(i%2==1){
                int mouse=part=="左键"?1:part=="右键"?2:0;
                float height=size*(mouse==0?1.46f:1.66f);
                float widthCap=mouse==0?span-4:height*44/64;
                var shape=KeyShape(Mathf.RoundToInt(widthCap/height*8),mouse);
                Art(shape,x+(span-widthCap)/2,y+(h-height)*.5f,widthCap,height,tint);
                if(mouse==0)Type(x+2,y-.5f,span-4,h,part,size-1,ui,tint,TextAnchor.MiddleCenter);
            }else if(!string.IsNullOrWhiteSpace(part))Type(x,y,span+2,h,part,size,font,tint);
            x+=span;
        }
    }
 }
}
