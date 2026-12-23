using UnityEngine;

namespace FeatherLine
{
    // Articulated training mannequin. All dimensions are metres.
    public sealed partial class CourtView
    {
        class Limb
        {
            public Transform thigh,sock,shoe,sole,band,hand,sleeve;
            public LimbSurface arm,leg;
            public Muscle armSkin,legSkin;
            public Raglan shoulderPanel;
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
        readonly Knit knit;
        readonly HeadRig model;
        readonly Vector3[] elbows=new Vector3[2];
        public readonly Transform root;
        readonly bool away;
        public bool Remote;
        readonly Material topKit,sleeveKit,paint,cord,trim;
        bool left;
        int previousBat=-1,previousLine=-1,previousKit=-1;
        string previousTag;
        public bool Wears(PlayerCard card){
            if(topKit.GetFloat("_Kit")!=card.kit || sleeveKit.GetFloat("_Kit")!=card.kit ||
               topKit.GetFloat("_Length")!=card.tag.Length)return false;
            for(int i=0;i<card.tag.Length;i++){
                var letters=topKit.GetVector(i<4?"_Letters":i<8?"_LettersB":"_LettersC");
                if(letters[i%4]!=card.tag[i]-'A')return false;
            }
            return true;
        }
        public void Dress(PlayerCard card){
            left=card.hand==1;
            body.localScale=new Vector3(1+card.build*.055f,1,1+card.build*.045f);
            if(previousTag==card.tag && previousBat==card.bat && previousLine==card.line && previousKit==card.kit)return;
            previousTag=card.tag;previousBat=card.bat;previousLine=card.line;previousKit=card.kit;
            paint.color=new Color32[]{new Color32(235,249,108,255),new Color32(255,83,59,255),new Color32(71,238,255,255)}[card.bat];
            cord.color=new Color32[]{new Color32(241,244,250,255),new Color32(255,193,83,255),new Color32(123,245,222,255)}[card.line];
            trim.color=new Color32[]{new Color32(194,242,58,255),new Color32(255,194,131,255),new Color32(147,247,215,255),new Color32(240,168,255,255)}[card.kit];
            topKit.SetFloat("_Kit",card.kit);sleeveKit.SetFloat("_Kit",card.kit);
            var ids=new Vector4[3];
            for(int i=0;i<card.tag.Length;i++)ids[i/4][i%4]=card.tag[i]-'A';
            topKit.SetVector("_Letters",ids[0]);topKit.SetVector("_LettersB",ids[1]);topKit.SetVector("_LettersC",ids[2]);
            topKit.SetFloat("_Length",card.tag.Length);
        }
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
            Material hair=Surface(0x171218), jersey=Surface(0xF1F4FA);
            Material accent=Surface(away?0xFA9863:0xC2F23A), frame=court.Ink(away?0xFF9B69:0xEBF96C);
            if(away)jersey=Surface(0xEA492D);
            Material black=new Material(fabric){color=new Color32(22,33,54,255)};
            var weave=Resources.Load<Texture2D>("Rubber");
            black.SetTexture("_Detail",weave);skin.SetTexture("_Detail",weave);
            body=Joint(player,"Chest");hip=Joint(player,"Hips");head=Joint(player,"Head");
            Part(hip,"Shorts",black,0,0,0,.39f,.30f,away?.29f:.265f);
            var portrait=away?null:Portrait("Complexion",0);
            var shirt=Part(body,"Shirt",jersey,0,0,0,1,1,1);
            if(!away)knit=new Knit(body,hip,shirt);
            else shirt.GetComponent<MeshFilter>().sharedMesh=Sections("Shirt",new[]{
                new Vector3(-.067f,.211f,.148f),new Vector3(-.044f,.213f,.151f),
                new Vector3(.055f,.182f,.131f),new Vector3(.12f,.18f,.127f),
                new Vector3(.295f,.216f,.151f),new Vector3(.392f,.228f,.137f),
                new Vector3(.435f,.214f,.122f),new Vector3(.49f,.09f,.083f)},80);
            // The pattern follows the actual jersey UVs, including the curved shoulder and hem.
            var print=Resources.Load<Texture2D>(away?"Away":"Home");
            var cloth=new Material(fabric);cloth.color=Color.white;cloth.mainTexture=print;if(!away)cloth.SetFloat("_Jersey",1);cloth.SetTexture("_Detail",weave);
            shirt.GetComponent<MeshRenderer>().sharedMaterial=cloth;
            if(away)Part(body,"Shoulder yoke",black,0,.40f,0,.44f,.17f,.238f);
            if(away)Part(body,"Collar",accent,0,.478f,0,.223f,.045f,.210f);
            neck=Part(player,"Neck",skin,0,0,0,.15f,.23f,.15f);
            if(!away){
                neck.GetComponent<MeshRenderer>().enabled=false;
                model=new HeadRig(head,body,portrait);
            }
            else {
            Part(head,"Head",skin,0,0,0,.211f,.265f,.22f);
            Part(head,"Hair",hair,0,.052f,-.024f,.227f,.232f,.239f);
            Part(head,"Fade",hair,0,.004f,-.068f,.194f,.171f,.142f);
            Part(head,"Nape",hair,0,-.037f,-.074f,.158f,.118f,.10f);
            Part(head,"Headband",black,0,.05f,-.022f,.234f,.016f,.249f,PrimitiveType.Cylinder);
            Part(head,"Nose",skin,0,-.02f,.108f,.031f,.051f,.028f);
            Part(head,"Expression",hair,0,-.065f,.099f,.052f,.008f,.008f);
            var strands=Surface(away?0x2E1B17:0x1B1820);
            for(int j=0;j<54;j++){
                float a=j*2.4f;
                var strand=Part(head,"Hair lock",strands,.064f*Mathf.Cos(a),.129f+.013f*Mathf.Sin(j*3.2f),.079f*Mathf.Sin(a)-.016f,.031f,.052f,.113f);
                strand.localRotation=Quaternion.Euler(20,15*j,away?16:-28);
            }
            }
            Material panel=null;
            if(!away){
                panel=new Material(black);
                panel.SetFloat("_Jersey",2);panel.SetFloat("_Cull",0);
            }
            topKit=cloth;sleeveKit=panel;trim=accent;paint=frame;cord=new Material(jersey);
            if(!away)topKit.SetTexture("_Names",Resources.Load<Texture2D>("NameAtlas"));
            var shorts=Sections("Shorts",new[]{new Vector3(-.48f,.56f,.5f),new Vector3(-.4f,.54f,.5f),new Vector3(.31f,.56f,.52f),new Vector3(.47f,.48f,.45f)});
            for(int i=0;i<2;i++){
                int sign=i*2-1; Limb l=limbs[i];
                if(away)Part(head,"Ear",skin,sign*.105f,-.012f,0,.038f,.068f,.046f);
                if(away)Part(head,"Eye",hair,sign*.043f,.001f,.101f,.019f,.012f,.011f);
                if(away)Part(head,"Brow",hair,sign*.043f,.021f,.102f,.044f,.007f,.009f);
                l.thigh=Part(player,"Shorts",black,0,0,0,1,1,1);
                if(!away)l.legSkin=new Muscle(player,portrait,false,i==0);
                else l.leg=new LimbSurface(player,skin,false);
                Part(l.thigh,"Team stripe",accent,sign*.535f,-.05f,.012f,.045f,.76f,.11f,PrimitiveType.Cube);
                l.sock=Part(player,"Sock",jersey,0,0,0,1,1,1,PrimitiveType.Cylinder);
                l.shoe=Part(player,"Shoe",jersey,0,0,0,.149f,.134f,.31f);
                l.sole=Part(player,"Sole",accent,0,0,0,.151f,.064f,.32f);
                if(!away)l.armSkin=new Muscle(player,portrait,true,i==0);
                else l.arm=new LimbSurface(player,skin,true);
                if(!away)l.shoulderPanel=new Raglan(player,body,sign,panel);
                else l.sleeve=Part(player,"Sleeve",black,0,0,0,1,1,1);
                if(away){
                    l.hand=Part(player,"Grip",skin,0,0,0,.084f,.115f,.096f);
                    for(int digit=0;digit<4;digit++)
                        Part(l.hand,"Finger",skin,.14f*sign,.255f-digit*.163f,.237f,.72f,.192f,.65f);
                    Part(l.hand,"Thumb",skin,-.27f*sign,.18f,.15f,.49f,.54f,.52f);
                }else{
                    l.hand=Joint(player,"Grip");
                    var palm=Surface(0xAF7354);
                    palm.SetFloat("_Smoothness",.18f);
                    Part(l.hand,"Palm",palm,-sign*.012f,0,-.013f,.068f,.094f,.055f);
                    Part(l.hand,"Thenar",palm,sign*.009f,.018f,-.009f,.055f,.059f,.049f);
                    for(int digit=0;digit<4;digit++){
                        float y=.031f-digit*.0205f;
                        float w=.022f-.0012f*digit;
                        Part(l.hand,"Knuckle",palm,-sign*.03f,y,.004f,w+.004f,w,.047f);
                        Part(l.hand,"Finger",palm,-sign*.011f,y,.024f,.05f-digit*.003f,w,w)
                            .localRotation=Quaternion.Euler(0,sign*11,sign*5);
                        Part(l.hand,"Tip",palm,sign*.012f,y,.019f,w,w*.93f,w*1.42f);
                    }
                    Part(l.hand,"Thumb",palm,sign*.025f,.025f,.006f,.031f,.035f,.059f)
                        .localRotation=Quaternion.Euler(-28,sign*23,0);
                }
                for(int groove=0;groove<6;groove++)
                    Part(l.shoe,"Outsole tread",black,0,-.43f,groove*.118f-.26f,.87f,.103f,.043f,PrimitiveType.Cube);
                Part(l.shoe,"Toe bumper",black,0,-.214f,.338f,.72f,.202f,.29f);
                Part(l.shoe,"Midsole",jersey,0,-.293f,0,1.056f,.33f,1.05f);
                Part(l.shoe,"Heel tab",accent,0,.17f,-.454f,.22f,.48f,.051f,PrimitiveType.Cube);
                if(away)l.sleeve.GetComponent<MeshFilter>().sharedMesh=Sections("Cuff",new[]{new Vector3(-.63f,.18f,.18f),new Vector3(-.57f,.36f,.38f),new Vector3(-.42f,.52f,.55f),new Vector3(-.22f,.56f,.56f),new Vector3(.06f,.52f,.53f),new Vector3(.29f,.49f,.48f),new Vector3(.40f,.49f,.47f),new Vector3(.5f,.5f,.48f)});
                if(away)Part(l.sleeve,"Piping",accent,0,.43f,0,1.01f,.024f,.98f,PrimitiveType.Cylinder);
                l.thigh.GetComponent<MeshFilter>().sharedMesh=shorts;
                Part(l.shoe,"Laces",black,0,.395f,.035f,.49f,.17f,.28f);
                Part(l.shoe,"Heel",black,0,.15f,-.34f,.77f,.65f,.24f);
                Part(l.sock,"Cuff",black,0,.813f,0,1.02f,.055f,1.02f,PrimitiveType.Cylinder);
                l.band=Part(player,"Wristband",accent,0,0,0,.073f,.029f,.073f,PrimitiveType.Cylinder);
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
                Part(racket,"String",cord,i*.016f,.52f,0,.002f,.25f*d,.002f,PrimitiveType.Cube);
                Part(racket,"String",cord,0,.52f+i*.021f,0,.194f*d,.002f,.002f,PrimitiveType.Cube);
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
            Pose(warmup,idleTime:t);
        }
        public void BodyShadow(Vector4[] data,int index){
            bool visible=root.gameObject.activeInHierarchy;
            data[index]=visible?hip.position:Vector3.down*10;
            data[index+1]=visible?neck.position:Vector3.down*10;
        }
        public void Feet(Vector4[] a,int i){
            for(int k=0;k<2;k++)a[i+k]=root.gameObject.activeSelf?limbs[k].sole.position:Vector3.down*10;
        }
        public Vector3 SweetSpot=>racket.position+racket.up*.52f;
        public Quaternion RacketRotation=>racket.rotation;
        public void Pose(Practice m,bool serving=false,float until=10,Vector3 outgoing=default,float? idleTime=null)
        {
            var pos=new Vector3((float)m.X,(float)m.Height,(float)m.Z);
            root.localPosition=(away||Remote)?new Vector3(-pos.x,pos.y,-pos.z):pos;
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
            // Solve neck, sleeves and jersey from the same final chest transform.
            if(idleTime.HasValue){
                float t=idleTime.Value,breath=Mathf.Sin(t*6);
                body.localRotation*=Quaternion.Euler(-6+.45f*breath,2.5f*Mathf.Sin(t*2),-3);
                body.localPosition+=Vector3.up*.0025f*breath;
            }
            neck.localPosition=body.localPosition+body.localRotation*Vector3.up*.50f;
            head.localPosition=neck.localPosition+new Vector3(0,away?.167f:.133f,.028f);
            head.localRotation=Quaternion.Euler(-24*prep-13*stroke.high*stroke.extend,yaw*.17f+stroke.weight*stroke.yaw*.31f,0);
            if(idleTime.HasValue)head.localRotation=Quaternion.Euler(-7,20+9*Mathf.Sin(idleTime.Value*2),3);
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
                if(away)l.leg.Fit(root,knee,foot);
                else l.legSkin.Fit(root,knee,foot,new Vector3(.38f*sign+v.x*.1f,0,1),Mathf.Clamp01(move*.56f+crouch+absorb));
                Bone(l.thigh,root,Vector3.Lerp(root,knee,.61f),away?.18f:.172f);
                l.sock.localRotation=Quaternion.FromToRotation(Vector3.up,knee-foot);
                l.sock.localPosition=Vector3.Lerp(foot,knee,.23f);
                float cuff=away?.129f:.105f;
                l.sock.localScale=new Vector3(cuff,(knee-foot).magnitude*.245f,cuff);
                l.shoe.localPosition=foot+new Vector3(0,-.021f,.046f);
                l.sole.localPosition=l.shoe.localPosition-Vector3.up*.051f;
                l.shoe.localRotation=l.sole.localRotation=Quaternion.Euler(lift*27,sign*12+v.x*4+prep*32,0);
                Vector3 shoulder=body.localPosition+body.localRotation*new Vector3(.213f*sign,.405f,0);
                bool hitting=i==(left?0:1);
                if(hitting)shoulder+=stroke.extend*new Vector3(0,.054f*stroke.high,.063f);
                Vector3 hand=shoulder+new Vector3(.136f*sign,-.207f-move*.084f,.394f+step*.152f);
                if(hitting){
                    if(left){
                        var mirrored=stroke;
                        mirrored.normal.x*=-1;mirrored.contact.x*=-1;
                        shoulder.x*=-1;hand.x*=-1;
                        mirrored.Swing(shoulder,ref hand,racket);
                        shoulder.x*=-1;hand.x*=-1;
                        var q=racket.localRotation;
                        racket.localRotation=new Quaternion(q.x,-q.y,-q.z,q.w);
                        racket.localPosition=hand;
                    }else stroke.Swing(shoulder,ref hand,racket);
                }
                else if(serving)hand=Vector3.Lerp(new Vector3(left?.045f:-.045f,1.19f,until==10?.41f:.65f),hand,until==10?0:Ease((stroke.time+.17f)/.17f));
                else {
                    var guide=new Vector3(-.12f,.36f,.41f);
                    hand=Vector3.Lerp(hand,shoulder+guide,prep);
                    hand+=new Vector3(-.23f*crouch,-.09f*stroke.extend,-.41f*crouch-.23f*stroke.extend);
                }
                Vector3 elbow=Bend(shoulder,hand,.322f,new Vector3(sign*(.68f+prep*.62f),-1+prep*.71f,-.45f-.57f*prep));
                elbows[i]=elbow;
                if(away)l.arm.Fit(shoulder,elbow,hand);
                else l.armSkin.Fit(shoulder,elbow,hand,new Vector3(sign*(.68f+prep*.62f),-1+prep*.71f,-.45f-.57f*prep),hitting?stroke.extend:prep);
                if(!away)l.shoulderPanel.Fit(shoulder,elbow);
                else Bone(l.sleeve,Vector3.Lerp(shoulder,body.localPosition+body.localRotation*Vector3.up*.405f,.12f),Vector3.Lerp(shoulder,elbow,.57f),.155f);
                l.band.localPosition=Vector3.Lerp(elbow,hand,.82f);
                l.band.localRotation=Quaternion.FromToRotation(Vector3.up,hand-elbow);
                l.hand.localPosition=hand;
                l.hand.localRotation=hitting?racket.localRotation:Quaternion.Euler(0,yaw,0);
            }
            knit?.Fit(elbows[0],elbows[1],phase,move);
            if(model!=null){
                float breath=serving?Ease((until-.22f)/.4f):0;
                head.localRotation*=Quaternion.Euler(breath*(3+4*Mathf.Sin(until*3)),breath*4*Mathf.Sin(until*2.7f),0);
                model.Fit(serving?1-Ease(Mathf.Abs(until-.97f)/.094f):0);
            }
        }
        }
    }
}
