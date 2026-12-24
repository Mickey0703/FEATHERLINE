using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FeatherLine {
 public sealed partial class CourtView {
    // In atlas pixel coordinates, measured from the top left.
    static readonly Rect[] panels={
        new Rect(0,0,2048,304),new Rect(0,320,1024,336),
        new Rect(0,672,1024,204),new Rect(1040,320,300,688)
    };
    static readonly Vector4[] floorTones={
        new Vector4(.002f,.192f,.101f),new Vector4(.004f,.146f,.205f),
        new Vector4(.016f,.106f,.244f),new Vector4(.016f,.182f,.166f),
        new Vector4(.05f,.075f,.245f),new Vector4(.061f,.048f,.158f)
    };
    static readonly int[] aprons={0x123C38,0x0D235B,0x5E1030,0x223343,0x291346,0x401C40};
    static readonly int[] accents={0xE5FF67,0x55EDF2,0xFF667A,0xF99253,0xC4ABFF,0xFFD073};
    static Color EventColor(int rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
    readonly List<(Renderer screen,Material original,int panel)> venueScreens=new List<(Renderer,Material,int)>();
    readonly Material[] tourPrint=new Material[4];
    Material apron,aisleLight;
    int dressedStop=-1;
    void SetVenue(int stop){
        if(stop==dressedStop)return;
        bool active=stop>=0;
        var art=active?Resources.Load<Texture2D>("Tour/Stop"+stop):null;
        if(active){
            art.filterMode=FilterMode.Trilinear;art.anisoLevel=8;art.wrapMode=TextureWrapMode.Clamp;
            for(int i=0;i<panels.Length;i++){
                var m=tourPrint[i];var p=panels[i];
                m.mainTexture=art;
                m.mainTextureScale=new Vector2((p.width-8)/art.width,(p.height-8)/art.height);
                m.mainTextureOffset=new Vector2((p.x+4)/art.width,1-(p.yMax-4)/art.height);
            }
        }
        foreach(var item in venueScreens){
            if(item.panel<0){item.screen.enabled=!active;continue;}
            if(item.panel==3||item.panel==0)item.screen.enabled=active;
            item.screen.sharedMaterial=active?tourPrint[item.panel]:item.original;
        }
        apron.color=EventColor(active?aprons[stop]:0x102C63);
        aisleLight.color=EventColor(active?accents[stop]:0x578BEC);
        rubber.SetVector("_Tone",floorTones[active?stop:0]);
        rubber.SetFloat("_Event",active?1:0);
        rubber.SetTexture("_Crest",art);
        dressedStop=stop;
    }
    void CreateTourSigns(){
        var shader=Resources.Load<Shader>("Signage");
        for(int i=0;i<tourPrint.Length;i++)tourPrint[i]=new Material(shader);
        void Sign(Transform parent,float x,float y,float z,float w,float h,int panel){
            var t=Part(parent,"Tour sign",tourPrint[panel],x,y,z,w,h,1,PrimitiveType.Quad);
            var screen=t.GetComponent<Renderer>();screen.enabled=false;
            screen.shadowCastingMode=ShadowCastingMode.Off;
            venueScreens.Add((screen,tourPrint[panel],panel));
        }
        Sign(transform,0,.49f,9.45f,6.27f,.94f,0);
        foreach(int side in new[]{-1,1})
            Sign(transform,side*4.62f,3.11f,9.56f,1.46f,3.37f,3);
    }
 }
}
