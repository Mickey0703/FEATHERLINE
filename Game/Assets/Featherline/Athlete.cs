using UnityEngine;

namespace Featherline
{
    // Articulated training mannequin. All dimensions are metres.
    public sealed partial class CourtView
    {
        class Limb
        {
            public Transform thigh,quad,knee,calf,sock,shoe,sole,upper,lower,hand,sleeve,elbowCap;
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
            Shader fabric=Resources.Load<Shader>("Competition");
            Material skin=new Material(fabric){color=away?new Color32(180,122,90,255):new Color32(181,120,86,255)};
            skin.SetFloat("_Skin",1);
            Material hair=Surface(0x140F14), jersey=Surface(0xF1F4FA);
            Material black=Surface(0x10182C), accent=Surface(away?0xFA9863:0xC2F23A), frame=court.Ink(away?0xFF9B69:0xEBF96C);
            if(away)jersey=Surface(0xEA492D);
            body=Joint(player,"Chest");hip=Joint(player,"Hips");head=Joint(player,"Head");
            Part(hip,"Shorts",black,0,0,0,.39f,.30f,.29f);
            var shirt=Part(body,"Shirt",jersey,0,0,0,1,1,1);
            shirt.GetComponent<MeshFilter>().sharedMesh=Sections("Shirt",new[]{
                new Vector3(-.067f,.211f,.148f),new Vector3(-.044f,.213f,.151f),
                new Vector3(.055f,.182f,.131f),new Vector3(.12f,.18f,.127f),
                new Vector3(.295f,.216f,.151f),new Vector3(.392f,.228f,.137f),
                new Vector3(.435f,.214f,.122f),new Vector3(.49f,.094f,.087f)},80);
            // The pattern follows the actual jersey UVs, including the curved shoulder and hem.
            var print=Resources.Load<Texture2D>(away?"Away":"Home");
            var cloth=new Material(fabric);cloth.color=Color.white;cloth.mainTexture=print;
            shirt.GetComponent<MeshRenderer>().sharedMaterial=cloth;
            Part(body,"Shoulder yoke",black,0,.40f,0,.44f,.17f,.238f);
            Part(body,"Collar",accent,0,.481f,0,.218f,.034f,.205f);
            neck=Part(player,"Neck",skin,0,0,0,.15f,.23f,.15f);
            Part(head,"Head",skin,0,0,0,.211f,.265f,.22f);
            Part(head,"Hair",hair,0,.052f,-.024f,.24f,.232f,.245f);
            Part(head,"Fade",hair,0,-.013f,-.078f,.196f,.151f,.137f);
            Part(head,"Headband",accent,0,.048f,0,.123f,.015f,.133f,PrimitiveType.Cylinder).localScale=new Vector3(.228f,.009f,.241f);
            Part(head,"Nose",skin,0,-.02f,.108f,.031f,.051f,.028f);
            Part(head,"Expression",hair,0,-.065f,.099f,.052f,.008f,.008f);
            var strands=Surface(away?0x39201B:0x232334);
            for(int j=0;j<54;j++){
                float a=j*2.4f;
                var strand=Part(head,"Hair lock",strands,.064f*Mathf.Cos(a),.129f+.013f*Mathf.Sin(j*3.2f),.079f*Mathf.Sin(a)-.016f,.031f,.052f,.113f);
                strand.localRotation=Quaternion.Euler(20,15*j,away?16:-28);
            }
            var shorts=Sections("Shorts",new[]{new Vector3(-.48f,.56f,.5f),new Vector3(-.4f,.54f,.5f),new Vector3(.31f,.56f,.52f),new Vector3(.47f,.48f,.45f)});
            var calf=Sections("Calf",new[]{new Vector3(-.49f,.32f,.32f),new Vector3(-.24f,.39f,.39f),new Vector3(-.09f,.515f,.524f),new Vector3(.07f,.462f,.448f),new Vector3(.4f,.361f,.33f),new Vector3(.49f,.28f,.29f)});
            for(int i=0;i<2;i++){
                int sign=i*2-1; Limb l=limbs[i];
                Part(head,"Ear",skin,sign*.105f,-.012f,0,.038f,.068f,.046f);
                Part(head,"Eye",hair,sign*.043f,.001f,.101f,.019f,.012f,.011f);
                Part(head,"Brow",hair,sign*.043f,.021f,.102f,.044f,.007f,.009f);
                l.thigh=Part(player,"Shorts",black,0,0,0,1,1,1);
                l.quad=Part(player,"Thigh",skin,0,0,0,1,1,1);
                l.knee=Part(player,"Knee",skin,0,0,0,.123f,.145f,.128f);
                Part(l.thigh,"Team stripe",accent,sign*.535f,-.05f,.012f,.045f,.76f,.11f,PrimitiveType.Cube);
                l.calf=Part(player,"Shin",skin,0,0,0,1,1,1);
                l.sock=Part(player,"Sock",jersey,0,0,0,1,1,1,PrimitiveType.Cylinder);
                l.shoe=Part(player,"Shoe",jersey,0,0,0,.149f,.134f,.31f);
                l.sole=Part(player,"Sole",accent,0,0,0,.151f,.064f,.32f);
                l.upper=Part(player,"Arm",skin,0,0,0,1,1,1);
                l.sleeve=Part(player,"Sleeve",black,0,0,0,1,1,1);
                l.lower=Part(player,"Forearm",skin,0,0,0,1,1,1);
                l.elbowCap=Part(player,"Elbow",skin,0,0,0,.083f,.087f,.084f);
                l.hand=Part(player,"Grip",skin,0,0,0,.084f,.115f,.096f);
                for(int digit=0;digit<4;digit++)
                    Part(l.hand,"Finger",skin,.14f*sign,.255f-digit*.163f,.237f,.72f,.192f,.65f);
                Part(l.hand,"Thumb",skin,-.27f*sign,.18f,.15f,.49f,.54f,.52f);
                Part(l.shoe,"Toe bumper",black,0,-.214f,.338f,.72f,.202f,.29f);
                Part(l.shoe,"Midsole",jersey,0,-.293f,0,1.056f,.33f,1.05f);
                Part(l.shoe,"Heel tab",accent,0,.17f,-.454f,.22f,.48f,.051f,PrimitiveType.Cube);
                l.upper.GetComponent<MeshFilter>().sharedMesh=Sections("Biceps",new[]{new Vector3(-.5f,.34f,.32f),new Vector3(-.33f,.44f,.45f),new Vector3(.06f,.57f,.56f),new Vector3(.42f,.6f,.62f),new Vector3(.5f,.42f,.44f)});
                l.lower.GetComponent<MeshFilter>().sharedMesh=Sections("Forearm",new[]{new Vector3(-.5f,.37f,.39f),new Vector3(-.24f,.52f,.54f),new Vector3(.13f,.46f,.43f),new Vector3(.43f,.32f,.32f),new Vector3(.5f,.34f,.33f)});
                l.sleeve.GetComponent<MeshFilter>().sharedMesh=Sections("Cuff",new[]{new Vector3(-.5f,.18f,.22f),new Vector3(-.28f,.55f,.53f),new Vector3(.40f,.49f,.47f),new Vector3(.5f,.5f,.48f)});
                Part(l.sleeve,"Piping",accent,0,.43f,0,1.01f,.024f,.98f,PrimitiveType.Cylinder);
                l.quad.GetComponent<MeshFilter>().sharedMesh=Sections("Quadriceps",new[]{new Vector3(-.5f,.48f,.49f),new Vector3(-.18f,.56f,.55f),new Vector3(.14f,.51f,.51f),new Vector3(.37f,.381f,.39f),new Vector3(.48f,.33f,.32f)});
                l.thigh.GetComponent<MeshFilter>().sharedMesh=shorts;
                l.calf.GetComponent<MeshFilter>().sharedMesh=calf;
                Part(l.shoe,"Laces",black,0,.395f,.035f,.49f,.17f,.28f);
                Part(l.shoe,"Heel",black,0,.15f,-.34f,.77f,.65f,.24f);
                Part(l.sock,"Cuff",black,0,.813f,0,1.02f,.055f,1.02f,PrimitiveType.Cylinder);
                Part(l.lower,"Wristband",accent,0,.31f,0,.85f,.083f,.85f,PrimitiveType.Cylinder);
                Part(l.shoe,"Side panel",black,sign*.45f,.01f,-.022f,.10f,.36f,.36f);
                Part(l.shoe,"Logo",accent,sign*.504f,.038f,-.012f,.018f,.12f,.23f,PrimitiveType.Cube);
                for(int row=0;row<3;row++)
                    Part(l.shoe,"Lace",jersey,0,.45f,.12f-.093f*row,.41f,.05f,.045f,PrimitiveType.Cube);
            }
            racket=Joint(player,"Racket");
            Part(racket,"Handle",jersey,0,.018f,0,.034f,.098f,.034f,PrimitiveType.Cylinder);
            Part(racket,"Cone",accent,0,.107f,0,.036f,.019f,.036f,PrimitiveType.Cylinder);
            Part(racket,"Ferrule",black,0,.129f,0,.021f,.007f,.021f,PrimitiveType.Cylinder);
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
        public void Feet(Vector4[] a,int i){
            for(int k=0;k<2;k++)a[i+k]=root.gameObject.activeSelf?limbs[k].sole.position:Vector3.down*10;
        }
        public Vector3 SweetSpot=>racket.position+racket.up*.52f;
        public Quaternion RacketRotation=>racket.rotation;
        public void Pose(Practice m,bool serving=false,float until=10,Vector3 outgoing=default)
        {
            var pos=new Vector3((float)m.X,(float)m.Height,(float)m.Z);
            root.localPosition=away?new Vector3(-pos.x,pos.y,-pos.z):pos;
            Vector3 v=new Vector3((float)m.VX,0,(float)m.VZ);
            float move=Mathf.Clamp01(v.magnitude/(until==10?4:1.9f)),phase=(float)m.Stride;
            float jump=(float)m.Height;
            float absorb=Mathf.SmoothStep(0,1,1-Mathf.Abs((float)m.Jump-.645f)/.082f);
            var stroke=new StrokeMotion(m,pos,until,outgoing,serving);
            float prep=stroke.coil*stroke.high;
            float crouch=stroke.weight*Mathf.Clamp01((1.35f-stroke.contact.y)*1.62f);
            float reachSide=Mathf.Clamp(stroke.contact.x,-.58f,.58f)*stroke.weight;
            float dip=prep*(1-stroke.extend)*.065f;
            Vector3 hips=new Vector3(reachSide*.29f,.865f+.036f*move*Mathf.Cos(2*phase)-crouch*.22f-absorb*.083f-dip,.01f);
            float yaw=stroke.turn+(1-stroke.weight)*(v.x*5+move*9*Mathf.Sin(phase));
            hip.localPosition=hips; hip.localRotation=Quaternion.Euler(0,yaw*.54f-stroke.extend*8,0);
            body.localPosition=hips+Vector3.up*.093f;
            body.localRotation=Quaternion.Euler(13-prep*22+v.z*2+25*crouch+absorb*8+stroke.weight*Ease(stroke.time/.18f)*12,yaw,-v.x*2+stroke.extend*stroke.high*14);
            neck.localPosition=body.localPosition+body.localRotation*Vector3.up*.50f;
            head.localPosition=neck.localPosition+new Vector3(0,.167f,.028f);
            head.localRotation=Quaternion.Euler(-24*prep-13*stroke.high*stroke.extend,yaw*.17f+stroke.weight*stroke.yaw*.31f,0);
            for(int i=0;i<2;i++){
                var l=limbs[i];int sign=i*2-1;
                float cycle=Mathf.Repeat(phase/(2*Mathf.PI)+i*.5f,1);
                float stance=until==10?.55f:Mathf.Lerp(.56f,.39f,Mathf.Clamp01(v.magnitude/3.8f));
                float step=(cycle<stance?1-2*cycle/stance:Mathf.SmoothStep(-1,1,(cycle-stance)/(1-stance)))*move;
                float lift=Mathf.Sin(Mathf.PI*Mathf.Clamp01((cycle-stance)/(1-stance)))*move;
                Vector3 foot=new Vector3(sign*(.256f-.075f*crouch-.09f*move),.105f+lift*.165f+jump*(i==0?.31f:.1f),.07f-i*.13f+sign*crouch*.56f-sign*jump*.65f-sign*prep*.235f);
                float halfStep=until==10?.31f:(.41f+.119f*v.magnitude)*stance;
                foot+=v.normalized*step*halfStep;
                if(sign*reachSide>0)foot.x+=reachSide*.41f;
                var root=hips+hip.localRotation*new Vector3(sign*.108f,0,0);
                Vector3 knee=Bend(root,foot,.433f,new Vector3(.38f*sign+v.x*.1f,0,1));
                Bone(l.quad,root,knee,.16f);
                l.knee.localPosition=knee;
                Bone(l.thigh,root,Vector3.Lerp(root,knee,.61f),.18f);
                Bone(l.calf,knee,foot,.117f);
                l.sock.localRotation=l.calf.localRotation;
                l.sock.localPosition=Vector3.Lerp(foot,knee,.23f);
                l.sock.localScale=new Vector3(.129f,(knee-foot).magnitude*.245f,.129f);
                l.shoe.localPosition=foot+new Vector3(0,-.021f,.046f);
                l.sole.localPosition=l.shoe.localPosition-Vector3.up*.051f;
                l.shoe.localRotation=l.sole.localRotation=Quaternion.Euler(lift*27,sign*12+v.x*4+prep*32,0);
                Vector3 shoulder=body.localPosition+body.localRotation*new Vector3(.213f*sign,.405f,0);
                if(i==1)shoulder+=stroke.extend*new Vector3(0,.054f*stroke.high,.063f);
                Vector3 hand=shoulder+new Vector3(.136f*sign,-.207f-move*.084f,.394f+step*.152f);
                if(i==1)stroke.Swing(shoulder,ref hand,racket);
                else if(serving)hand=Vector3.Lerp(new Vector3(-.045f,1.19f,until==10?.41f:.65f),hand,until==10?0:Ease((stroke.time+.17f)/.17f));
                else {
                    var guide=new Vector3(-.12f,.36f,.41f);
                    hand=Vector3.Lerp(hand,shoulder+guide,prep);
                    hand+=new Vector3(-.23f*crouch,-.09f*stroke.extend,-.41f*crouch-.23f*stroke.extend);
                }
                Vector3 elbow=Bend(shoulder,hand,.322f,new Vector3(sign*(.68f+prep*.62f),-1+prep*.71f,-.45f-.57f*prep));
                l.elbowCap.localPosition=elbow;
                Bone(l.upper,shoulder,elbow,.101f);
                Bone(l.sleeve,shoulder,Vector3.Lerp(shoulder,elbow,.57f),.151f);
                Bone(l.lower,elbow,hand,.088f);
                l.hand.localPosition=hand;
                l.hand.localRotation=i==1?racket.localRotation:Quaternion.Euler(0,yaw,0);
            }
        }
        }
    }
}
