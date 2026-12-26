using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace FeatherLine {
 public sealed partial class CourtView {
    void Board(Transform parent,float x,float y,float z,float w,float h,float yaw,string id){
        var m=new Material(Resources.Load<Shader>("Signage"));
        var print=Resources.Load<Texture2D>(id);
        print.filterMode=FilterMode.Trilinear;print.anisoLevel=8;
        print.wrapMode=TextureWrapMode.Clamp;
        m.mainTexture=print;
        var q=Part(parent,"LED "+id,m,x,y,z,w,h,1,PrimitiveType.Quad);
        q.localRotation=Quaternion.Euler(0,yaw,0);
        var screen=q.GetComponent<Renderer>();
        screen.shadowCastingMode=ShadowCastingMode.Off;
        if(parent!=transform && Mathf.Abs(x)<3)venueScreens.Add((screen,m,-1));
        else if(id=="Rail" || id=="Final")venueScreens.Add((screen,m,y>5?2:1));
    }
    Material rubber;
    readonly Vector4[] soles=new Vector4[4], torso=new Vector4[4];
    void FootShadows(){
        if(!rubber)return;
        human.Feet(soles,0);opponent.Feet(soles,2);
        Shader.SetGlobalVectorArray("_FeatherFeet",soles);
        human.BodyShadow(torso,0);opponent.BodyShadow(torso,2);
        Shader.SetGlobalVectorArray("_FeatherBody",torso);
    }
    void DressCourt(Light key){
        rubber=new Material(Resources.Load<Shader>("Taraflex"));
        rubber.SetTexture("_Grain",Resources.Load<Texture2D>("Rubber"));
        transform.Find("Mat").GetComponent<Renderer>().sharedMaterial=rubber;
        var navy=apron=Surface(0x102C63,.24f);
        var steel=Surface(0x47516A,.48f);
        var led=Ink(0xffffff);led.color=new Color(3,3.6f,4);
        foreach(Transform t in transform){
            switch(t.name){
                case "Surround":t.GetComponent<Renderer>().sharedMaterial=navy;break;
                case "Stripe":case "Ribbon":case "Panel":case "Light rail":case "Vertical slat":case "Flood": t.gameObject.SetActive(false);break;
                case "Baseline":case "Sideline":case "Service":
                    t.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;break;
            }
        }
        foreach(int d in new[]{-1,1}){
            for(int j=-4;j<=4;j++)
                Board(transform,5.05f*d,.39f,j*2.22f,2.19f,.73f,90*d,j%3==0?"Final":j%3==1?"Club":"Rail");
            for(int j=0;j<5;j++){
                float x=d*(3.5f+j*.45f);
                Box("Light housing",steel,x,6.76f,9.57f,.438f,.49f,.34f);
                for(int k=0;k<3;k++)
                    Box("LED bank",led,x,6.6f+k*.15f,9.388f,.38f,.093f,.025f);
            }
            for(int i=0;i<8;i++){
                float y=1.15f+i*.51f;
                Box("Step",navy,d*4.95f,y,9.8f+i*.25f,.58f,.4f,.32f);
                Box("Guide light",Ink(0x6A9DCB),d*4.95f,y+.16f,9.62f+i*.25f,.37f,.022f,.02f);
            }
            var l=Joint(transform,"Cross light").gameObject.AddComponent<Light>();
            l.type=LightType.Spot;l.range=16;l.spotAngle=80;l.innerSpotAngle=44;
            l.transform.position=new Vector3(4*d,6,3*d);
            l.transform.LookAt(new Vector3(0,1,2*d));
            l.color=d>0?new Color(.82f,.91f,1):new Color(1,.91f,.79f);
            l.intensity=34;
        }
        for(int j=-4;j<=4;j++)
            Board(transform,j*2.30f,6.17f,10.15f,2.28f,.46f,0,"Rail");
        // Umpire ladder and padded chair outside the doubles sideline.
        for(int i=0;i<2;i++){
            float z=.25f-i*.5f;
            Box("Rail",steel,-3.78f,1,z,.046f,2,.046f);
            Box("Brace",steel,-4.11f,.82f,z,.045f,1.75f,.045f).transform.localRotation=Quaternion.Euler(0,0,-19);
        }
        for(int j=0;j<6;j++)Box("Rung",steel,-4.36f+j*.086f,.18f+j*.25f,0,.1f,.033f,.5f);
        Box("Seat",navy,-3.87f,1.66f,0,.57f,.115f,.61f);
        Box("Seat back",navy,-4.14f,1.94f,0,.09f,.61f,.61f);
        var uniform=Surface(0x111928);
        var skin=Surface(0x97674e);
        void Form(Material m,float x,float y,float z,float w,float h,float depth,float tilt=0){
            var part=Piece("Umpire",m,new Vector3(x,y,z),new Vector3(w,h,depth),PrimitiveType.Sphere);
            part.transform.rotation=Quaternion.Euler(0,0,tilt);
        }
        Form(uniform,-3.84f,2,0,.31f,.66f,.46f,-7);
        Form(skin,-3.76f,2.426f,0,.23f,.288f,.219f);
        Form(uniform,-3.79f,2.51f,0,.252f,.165f,.23f);
        Form(skin,-3.65f,2.418f,0,.041f,.052f,.037f);
        Form(uniform,-3.66f,2.375f,0,.012f,.008f,.049f);
        Box("Scoring tablet",steel,-3.47f,1.93f,0,.21f,.019f,.317f).transform.localRotation=Quaternion.Euler(0,0,26);
        foreach(int d in new[]{-1,1}){
            Form(uniform,-3.657f,2.438f,d*.041f,.012f,.011f,.027f);
            Form(skin,-3.773f,2.416f,d*.107f,.041f,.063f,.031f);
            Form(skin,-3.48f,1.922f,d*.136f,.119f,.062f,.084f);
            Form(uniform,-3.62f,1.76f,d*.123f,.59f,.176f,.18f);
            Form(uniform,-3.418f,1.57f,d*.123f,.141f,.486f,.143f,-8);
            Form(uniform,-3.38f,1.345f,d*.123f,.24f,.116f,.138f);
            Form(uniform,-3.786f,2.084f,d*.206f,.135f,.346f,.125f,18);
            Form(skin,-3.612f,1.94f,d*.202f,.347f,.103f,.1f,-13);
        }
        Board(transform,-3.89f,.94f,-.29f,.64f,.38f,0,"Club");
        key.intensity=1.42f;key.shadowStrength=.80f;
        key.color=new Color(1,.963f,.92f);
        RenderSettings.ambientLight=new Color(.39f,.46f,.57f);
        eye.GetUniversalAdditionalCameraData().renderPostProcessing=true;
        var volume=Joint(transform,"Arena grade").gameObject.AddComponent<Volume>();
        volume.isGlobal=true;
        var glow=volume.profile.Add<Bloom>();
        glow.threshold.Override(1.17f);glow.intensity.Override(.093f);glow.scatter.Override(.49f);
        var lens=volume.profile.Add<Vignette>();
        lens.intensity.Override(.22f);lens.smoothness.Override(.48f);
        var tone=volume.profile.Add<Tonemapping>();
        tone.mode.Override(TonemappingMode.Neutral);
        var grade=volume.profile.Add<ColorAdjustments>();
        grade.contrast.Override(10f);grade.saturation.Override(6f);
        ArenaLighting();CreateTourSigns();
    }
 }
}
