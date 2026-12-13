using UnityEngine;

namespace Featherline
{
    // Articulated training mannequin. All dimensions are metres.
    public sealed partial class CourtView
    {
        class Limb
        {
            public Transform thigh,quad,knee,calf,sock,shoe,sole,upper,lower,hand,sleeve;
        }
        Figure human,opponent;
        Transform player {get{return human.root;}}
        void Pose(){human.Pose(practice);}
        Transform Part(Transform parent,string label,Material m,float x,float y,float z,float w,float h,float d,PrimitiveType shape=PrimitiveType.Sphere)
        {
            Transform t=Piece(label,m,Vector3.zero,Vector3.one,shape).transform;
            t.SetParent(parent,false);t.localPosition=new Vector3(x,y,z);
            t.localScale=new Vector3(w,h,d);
            return t;
        }
        static Transform Joint(Transform parent,string label)
        {
            Transform t=new GameObject(label).transform;t.SetParent(parent,false);return t;
        }
        Material Ink(int rgb){return new Material(lineShader){color=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255)};}
        void CreatePlayer()
        {
            human=new Figure(this,false);
            opponent=new Figure(this,true);
            opponent.root.gameObject.SetActive(false);
        }
        sealed class Figure
        {
        readonly Limb[] limbs={new Limb(),new Limb()};
        Transform body,hip,head,racket,neck;
        public readonly Transform root;
        readonly bool away;
        public Figure(CourtView court,bool away)
        {
            this.away=away;
            Transform player=root=Joint(court.transform,away?"Rival":"Athlete");
            if(away)player.localRotation=Quaternion.Euler(0,180,0);
            Material Surface(int rgb)=>court.Surface(rgb);
            Transform Part(Transform parent,string label,Material mat,float x,float y,float z,float w,float h,float d,PrimitiveType shape=PrimitiveType.Sphere)
                =>court.Part(parent,label,mat,x,y,z,w,h,d,shape);
            Material skin=Surface(away?0xBD805F:0xC18C6B), hair=Surface(0x140F14), jersey=Surface(0xDBECE8);
            Material black=Surface(0x122638), accent=Surface(away?0xFA9863:0xC2F23A), frame=court.Ink(away?0xFF9B69:0xEBF96C);
            if(away)jersey=Surface(0xEA492D);
            body=Joint(player,"Chest");hip=Joint(player,"Hips");head=Joint(player,"Head");
            Part(hip,"Shorts",black,0,0,0,.39f,.30f,.29f);
            var shirt=Part(body,"Shirt",jersey,0,0,0,1,1,1);
            shirt.GetComponent<MeshFilter>().sharedMesh=Sections("Shirt",new[]{
                new Vector3(-.067f,.211f,.148f),new Vector3(-.044f,.213f,.151f),
                new Vector3(.055f,.182f,.131f),new Vector3(.12f,.18f,.127f),
                new Vector3(.295f,.216f,.151f),new Vector3(.392f,.228f,.137f),
                new Vector3(.435f,.214f,.122f),new Vector3(.49f,.094f,.087f)},36);
            // The pattern follows the actual jersey UVs, including the curved shoulder and hem.
            var print=new Texture2D(512,256,TextureFormat.RGBA32,true);
            var texture=new Color32[512*256];
            for(int y=0;y<256;y++)for(int x=0;x<512;x++){
                float u=(x-256)/512f,v=y/256f;
                float side=Mathf.Abs(u);
                bool trim=v>.62f+.28f*side || v<.035f || side>.17f&&side<.25f;
                bool band=Mathf.Abs(v-.60f-.28f*side)<.012f || Mathf.Abs(side-.158f)<.007f;
                float slant=-u-(v-.4f)*.052f;
                bool number=v>.34f && v<.54f && (
                    (slant>-.084f && slant<-.013f && (slant<-.065f || slant>-.032f || v<.364f || v>.516f)) ||
                    (slant>.005f && slant<.082f && (v>.516f||Mathf.Abs(slant-.032f-.23f*(v-.34f))<.010f)));
                Color panel=Color.Lerp(jersey.color,black.color,.20f*Mathf.SmoothStep(1,0,v*3.2f)+.03f*Mathf.Sin(x*1.65f)*Mathf.Cos(y*2.5f));
                if(v<.31f && Mathf.Repeat((v+.35f*side)*42f,1)<.24f)panel*=.90f;
                texture[y*512+x]=number?(away?Color.white:black.color):band?accent.color:trim?black.color:panel;
            }
            print.SetPixels32(texture);print.Apply(true,true);
            var cloth=new Material(jersey);cloth.color=Color.white;cloth.mainTexture=print;
            shirt.GetComponent<MeshRenderer>().sharedMaterial=cloth;
            Part(body,"Shoulder yoke",black,0,.406f,0,.51f,.21f,.265f);
            Part(body,"Collar",accent,0,.48f,0,.218f,.066f,.205f);
            neck=Part(player,"Neck",skin,0,0,0,.15f,.23f,.15f);
            Part(head,"Head",skin,0,0,0,.211f,.265f,.22f);
            Part(head,"Hair",hair,0,.052f,-.024f,.24f,.232f,.245f);
            Part(head,"Fade",hair,0,-.013f,-.078f,.196f,.151f,.137f);
            Part(head,"Headband",accent,0,.048f,0,.123f,.015f,.133f,PrimitiveType.Cylinder).localScale=new Vector3(.249f,.015f,.27f);
            Part(head,"Nose",skin,0,-.02f,.108f,.031f,.051f,.028f);
            Part(head,"Expression",hair,0,-.065f,.099f,.052f,.008f,.008f);
            var strands=Surface(away?0x39201B:0x232334);
            for(int j=0;j<20;j++){
                float a=j*2.4f;
                var strand=Part(head,"Hair lock",strands,.064f*Mathf.Cos(a),.123f+.017f*Mathf.Sin(j*3.2f),.079f*Mathf.Sin(a)-.016f,.059f,.082f,.135f);
                strand.localRotation=Quaternion.Euler(20,15*j,away?16:-28);
            }
            var shorts=Sections("Shorts",new[]{new Vector3(-.48f,.56f,.5f),new Vector3(-.4f,.54f,.5f),new Vector3(.31f,.56f,.52f),new Vector3(.47f,.48f,.45f)});
            var calf=Sections("Calf",new[]{new Vector3(-.49f,.32f,.32f),new Vector3(-.24f,.39f,.39f),new Vector3(.17f,.56f,.54f),new Vector3(.4f,.49f,.45f),new Vector3(.49f,.28f,.29f)});
            for(int i=0;i<2;i++){
                int sign=i*2-1; Limb l=limbs[i];
                Part(head,"Ear",skin,sign*.105f,-.012f,0,.038f,.068f,.046f);
                Part(head,"Eye",hair,sign*.043f,.001f,.101f,.019f,.012f,.011f);
                Part(head,"Brow",hair,sign*.043f,.021f,.102f,.044f,.007f,.009f);
                l.thigh=Part(player,"Shorts",black,0,0,0,1,1,1);
                l.quad=Part(player,"Thigh",skin,0,0,0,1,1,1);
                l.knee=Part(player,"Knee",skin,0,0,0,.118f,.129f,.124f);
                Part(l.thigh,"Team stripe",accent,sign*.535f,-.05f,.012f,.045f,.76f,.11f,PrimitiveType.Cube);
                l.calf=Part(player,"Shin",skin,0,0,0,1,1,1);
                l.sock=Part(player,"Sock",jersey,0,0,0,1,1,1,PrimitiveType.Cylinder);
                l.shoe=Part(player,"Shoe",jersey,0,0,0,.149f,.134f,.31f);
                l.sole=Part(player,"Sole",accent,0,0,0,.151f,.064f,.32f);
                l.upper=Part(player,"Arm",skin,0,0,0,1,1,1);
                l.sleeve=Part(player,"Sleeve",black,0,0,0,1,1,1);
                l.lower=Part(player,"Forearm",skin,0,0,0,1,1,1);
                l.hand=Part(player,"Grip",skin,0,0,0,.097f,.128f,.108f);
                l.thigh.GetComponent<MeshFilter>().sharedMesh=shorts;
                l.calf.GetComponent<MeshFilter>().sharedMesh=calf;
                Part(l.shoe,"Laces",black,0,.395f,.035f,.49f,.17f,.28f);
                Part(l.shoe,"Heel",black,0,.15f,-.34f,.77f,.65f,.24f);
                Part(l.sock,"Cuff",black,0,.813f,0,1.02f,.055f,1.02f,PrimitiveType.Cylinder);
                Part(l.lower,"Wristband",accent,0,-.28f,0,1.02f,.097f,1.02f,PrimitiveType.Cylinder);
                Part(l.shoe,"Side panel",black,sign*.45f,.01f,-.022f,.10f,.36f,.36f);
                Part(l.shoe,"Logo",accent,sign*.504f,.038f,-.012f,.018f,.12f,.23f,PrimitiveType.Cube);
                for(int row=0;row<3;row++)
                    Part(l.shoe,"Lace",jersey,0,.45f,.12f-.093f*row,.41f,.05f,.045f,PrimitiveType.Cube);
            }
            racket=Joint(player,"Racket");
            Part(racket,"Handle",black,0,.02f,0,.037f,.106f,.037f,PrimitiveType.Cylinder);
            Part(racket,"Shaft",frame,0,.244f,0,.011f,.159f,.011f,PrimitiveType.Cylinder);
            for(int i=0;i<24;i++){
                float t=i*Mathf.PI/12;
                Vector3 a=Hoop(t),b=Hoop(t+Mathf.PI/12);
                Bone(Part(racket,"Rim",frame,0,0,0,1,1,1),a,b,.014f);
            }
            for(int i=-5;i<=5;i++){
                float d=Mathf.Sqrt(1-i*i/36f);
                Part(racket,"String",jersey,i*.016f,.52f,0,.002f,.25f*d,.002f,PrimitiveType.Cube);
                Part(racket,"String",jersey,0,.52f+i*.021f,0,.194f*d,.002f,.002f,PrimitiveType.Cube);
            }
        }
        static Vector3 Hoop(float a){return new Vector3(Mathf.Cos(a)*.1f,.52f+Mathf.Sin(a)*.128f,0);}
        static void Bone(Transform part,Vector3 a,Vector3 b,float w)
        {
            part.localPosition=(a+b)*.5f;
            part.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
            part.localScale=new Vector3(w,(a-b).magnitude+w*.59f,w);
        }
        static Vector3 Bend(Vector3 a,Vector3 b,float length,Vector3 pole)
        {
            Vector3 d=b-a;
            return (a+b)*.5f+Vector3.ProjectOnPlane(pole,d).normalized*Mathf.Sqrt(Mathf.Max(0,length*length-d.sqrMagnitude*.25f));
        }
        readonly Practice warmup=new Practice();
        public void Idle(float t){
            warmup.Z=-3.47;
            warmup.X=.68;
            warmup.Swing=2;
            Pose(warmup);
            body.localRotation*=Quaternion.Euler(-6+2*Mathf.Sin(t*6),10*Mathf.Sin(t*2),-3);
            head.localRotation=Quaternion.Euler(-7,20+12*Mathf.Sin(t*2),3);
            body.localPosition+=Vector3.up*.008f*Mathf.Sin(t*6);
        }
        public void Pose(Practice m,bool serving=false)
        {
            var pos=new Vector3((float)m.X,(float)m.Height,(float)m.Z);
            root.localPosition=away?new Vector3(-pos.x,pos.y,-pos.z):pos;
            Vector3 v=new Vector3((float)m.VX,0,(float)m.VZ);
            float move=Mathf.Clamp01(v.magnitude/4),phase=(float)m.Stride;
            float jump=(float)m.Height;
            float absorb=Mathf.Clamp01(1-Mathf.Abs((float)m.Jump-.645f)/.082f);
            float time=(float)m.Swing;
            bool armed=m.Armed.HasValue;
            Vector3 hit=World(m.Contact)-pos;
            float follow=Mathf.Clamp01(time/(m.Style==Variant.Snap?.18f:m.Style==Variant.Power?.31f:.26f)),release=Mathf.SmoothStep(0,1,(time-.24f)/.26f);
            float crouch=(1-release)*Mathf.Clamp01((1.32f-hit.y)*1.1f);
            Vector3 hips=new Vector3(0,.89f+.042f*move*Mathf.Cos(2*phase)-crouch*.22f-absorb*.083f,.01f);
            float read=m.Phase==Stage.Incoming && m.Ball.P.Z<0 ? Mathf.Clamp01((float)(4.25-m.Ball.P.Y))*Mathf.Clamp01(2.35f-Mathf.Abs((float)m.Ball.P.X-pos.x)):0;
            float prep=m.Visible==Shot.Drop?.34f:m.Visible==Shot.Smash?1:m.Visible==Shot.Clear?.79f:armed?.55f:read*.66f;
            float reachSide=Mathf.Clamp(hit.x,-.58f,.58f)*(1-release);
            hips.x+=reachSide*.36f;
            float yaw=release*(prep*28+v.x*3)+(1-release)*Mathf.Lerp(-13,m.Stroke==Shot.Drop?-23:-44,follow);
            hip.localPosition=hips; hip.localRotation=Quaternion.Euler(0,yaw*.35f,0);
            body.localPosition=hips+Vector3.up*.093f;
            body.localRotation=Quaternion.Euler(12+v.z*2+20*crouch+absorb*8,yaw,-v.x*2);
            neck.localPosition=body.localPosition+body.localRotation*Vector3.up*.50f;
            head.localPosition=neck.localPosition+new Vector3(0,.167f,.028f);
            head.localRotation=Quaternion.Euler(-10*read,yaw*.4f,0);
            for(int i=0;i<2;i++){
                var l=limbs[i];int sign=i*2-1;
                float step=Mathf.Sin(phase)*sign*move;
                Vector3 foot=new Vector3(sign*(.256f+.13f*crouch),.105f+Mathf.Max(0,Mathf.Cos(phase)*sign)*.16f*move+.14f*jump,.07f-i*.13f+sign*crouch*.23f);
                foot+=v.normalized*step*.245f;
                if(sign*reachSide>0)foot.x+=reachSide*.64f;
                var root=hips+new Vector3(sign*.108f,0,0);
                Vector3 knee=Bend(root,foot,.433f,new Vector3(.29f*sign,0,1));
                Bone(l.quad,root,knee,.151f);
                l.knee.localPosition=knee;
                Bone(l.thigh,root,Vector3.Lerp(root,knee,.61f),.18f);
                Bone(l.calf,knee,foot,.105f);
                l.sock.localRotation=l.calf.localRotation;
                l.sock.localPosition=Vector3.Lerp(foot,knee,.23f);
                l.sock.localScale=new Vector3(.122f,(knee-foot).magnitude*.255f,.122f);
                l.shoe.localPosition=foot+new Vector3(0,-.019f,.046f);
                l.sole.localPosition=l.shoe.localPosition-Vector3.up*.051f;
                l.shoe.localRotation=l.sole.localRotation=Quaternion.Euler(0,sign*12,0);
                Vector3 shoulder=body.localPosition+body.localRotation*new Vector3(.213f*sign,.405f,0);
                Vector3 hand=shoulder+new Vector3(.136f*sign,-.207f,.394f-step*.085f);
                if(i==1){
                    hand+=new Vector3(.144f*prep,.439f*prep,-.44f*prep);
                    Vector3 axis=new Vector3(.42f,1,.27f-.85f*prep).normalized;
                    Vector3 reach=(hit-shoulder).normalized;
                    Vector3 end=m.Stroke==Shot.Drop?new Vector3(.16f,1.26f,.54f):new Vector3(-.21f,1.08f,.51f);
                    if(m.Style==Variant.Slice)end=new Vector3(-.12f,1.32f,.39f);
                    if(m.Style==Variant.Cross)end=new Vector3(.32f*Mathf.Sign((float)m.AimX),1.07f,.46f);
                    if(m.Style==Variant.Snap)end=new Vector3(.09f,1.38f,.5f);
                    if(read>0 && time>.5f && !serving){
                        Vector3 ball=World(m.Ball.P)-pos;
                        Vector3 to=(ball-shoulder).normalized;
                        float blend=read*Mathf.Clamp01((1.62f-(ball-shoulder).magnitude)*2.1f);
                        hand=Vector3.Lerp(hand,shoulder+to*.54f,blend);
                        axis=Vector3.Slerp(axis,to,blend);
                    }
                    hand=Vector3.Lerp(Vector3.Lerp(hit-reach*.52f,end,follow),hand,release);
                    axis=Vector3.Slerp(Vector3.Slerp(reach,new Vector3(-.74f,-.32f,.51f),follow),axis,release);
                    if(serving){
                        hand=new Vector3(.39f,1.21f,.27f);
                        axis=new Vector3(-.64f,-.58f,.5f).normalized;
                    }
                    racket.localPosition=hand;
                    float cut=m.Style==Variant.Slice?48:m.Style==Variant.Cross?35*Mathf.Sign((float)m.AimX):0;
                    racket.localRotation=Quaternion.FromToRotation(Vector3.up,axis)*Quaternion.Euler(0,cut*(1-release),0);
                }else if(serving)hand=new Vector3(-.045f,1.19f,.41f);
                else hand+=Vector3.up*.30f*prep;
                Vector3 elbow=Bend(shoulder,hand,.322f,new Vector3(sign*.68f,-1,-.45f));
                Bone(l.upper,shoulder,elbow,.101f);
                Bone(l.sleeve,shoulder,Vector3.Lerp(shoulder,elbow,.57f),.151f);
                Bone(l.lower,elbow,hand,.088f);
                l.hand.localPosition=hand;
            }
        }
        }
    }
}
