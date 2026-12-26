using UnityEngine;

namespace FeatherLine
{
    // Player-local rig. All dimensions are metres.
    public sealed partial class CourtView
    {
        class Limb
        {
            public Transform thigh,sock,shoe,sole,band,hand;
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
        // Stride is distance-driven, shared by live play, remote poses and recordings.
        // Hold the support foot in court space until toe-off, even when braking.
        struct Support {
            Vector3 anchor;
            double clock;
            float lastCycle;
            bool planted;
            public Vector3 Place(Vector3 pos,Vector3 foot,float cycle,float stance,Practice m,bool active){
                if(!active || cycle>=stance){planted=false;return foot;}
                Vector3 world=pos+foot;
                if(!planted || cycle<lastCycle || m.Clock<clock || m.Clock-clock>.12 ||
                    (anchor-world).sqrMagnitude>.12f){
                    anchor=world;planted=true;
                }
                lastCycle=cycle;clock=m.Clock;
                var offset=Vector3.ClampMagnitude(anchor-world,.155f);
                offset.y=0;
                return foot+offset*Ease((stance-cycle)/.10f);
            }
        }
        readonly Support[] plants=new Support[2];
        public bool LeftHanded=>left;
        public int KitIndex=>Mathf.Max(0,previousKit);
        public bool Wears(PlayerCard card){
            if(topKit.GetFloat("_Kit")!=card.kit || sleeveKit.GetFloat("_Kit")!=card.kit ||
               topKit.GetFloat("_Length")!=card.tag.Length)return false;
            for(int i=0;i<card.tag.Length;i++){
                var letters=topKit.GetVector(i<4?"_Letters":i<8?"_LettersB":"_LettersC");
                if(letters[i%4]!=card.tag[i]-'A')return false;
            }
            return true;
        }
        public void Dress(PlayerCard card,int association=0){
            var code=WorldTour.Countries[association];
            topKit.SetVector("_Association",new Vector4(code[0]-'A',code[1]-'A',code[2]-'A',association));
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
            Material jersey=Surface(0xF1F4FA);
            Material accent=Surface(away?0xFA9863:0xC2F23A), frame=court.Surface(away?0xFF9B69:0xEBF96C,.68f);
            Material black=new Material(fabric){color=new Color32(22,33,54,255)};
            var weave=Resources.Load<Texture2D>("Rubber");
            black.SetTexture("_Detail",weave);
            body=Joint(player,"Chest");hip=Joint(player,"Hips");head=Joint(player,"Head");
            Part(hip,"Shorts",black,0,0,0,.39f,.30f,away?.29f:.265f);
            var portrait=Portrait("Complexion",0);
            if(away)portrait.SetColor("_Tint",new Color(.90f,.82f,.77f));
            var shirt=Part(body,"Shirt",jersey,0,0,0,1,1,1);
            knit=new Knit(body,hip,shirt);
            // The pattern follows the actual jersey UVs, including the curved shoulder and hem.
            var print=Resources.Load<Texture2D>("Home");
            var cloth=new Material(fabric);cloth.color=Color.white;cloth.mainTexture=print;cloth.SetFloat("_Jersey",1);cloth.SetTexture("_Detail",weave);
            shirt.GetComponent<MeshRenderer>().sharedMaterial=cloth;
            neck=Joint(player,"Neck");
            model=new HeadRig(head,body,portrait,away);
            if(away){
                var band=Part(head,"Headband",black,0,.054f,-.006f,.193f,.028f,.237f,PrimitiveType.Cylinder);
                band.localRotation=Quaternion.Euler(-4,0,0);
                Part(band,"Binding",accent,0,.69f,0,1.008f,.066f,1.008f,PrimitiveType.Cylinder);
            }
            var panel=new Material(black);
            panel.SetFloat("_Jersey",2);panel.SetFloat("_Cull",0);
            topKit=cloth;sleeveKit=panel;trim=accent;paint=frame;cord=new Material(jersey);
            topKit.SetTexture("_Names",Resources.Load<Texture2D>("NameAtlas"));
            var shorts=Sections("Shorts",new[]{new Vector3(-.48f,.56f,.5f),new Vector3(-.4f,.54f,.5f),new Vector3(.31f,.56f,.52f),new Vector3(.47f,.48f,.45f)});
            for(int i=0;i<2;i++){
                int sign=i*2-1; Limb l=limbs[i];
                l.thigh=Part(player,"Shorts",black,0,0,0,1,1,1);
                l.legSkin=new Muscle(player,portrait,false,i==0);
                Part(l.thigh,"Team stripe",accent,sign*.535f,-.05f,.012f,.045f,.76f,.11f,PrimitiveType.Cube);
                l.sock=Part(player,"Sock",jersey,0,0,0,1,1,1,PrimitiveType.Cylinder);
                l.shoe=Part(player,"Shoe",jersey,0,0,0,.149f,.134f,.31f);
                l.sole=Part(player,"Sole",accent,0,0,0,.151f,.064f,.32f);
                l.shoe.GetComponent<MeshFilter>().sharedMesh=ShoeLast(sign,false);
                l.sole.GetComponent<MeshFilter>().sharedMesh=ShoeLast(sign,true);
                l.armSkin=new Muscle(player,portrait,true,i==0);
                l.shoulderPanel=new Raglan(player,body,sign,panel);
                {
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
                var foam=Part(l.shoe,"Midsole",jersey,0,-.212f,0,1.02f,.32f,1.023f);
                foam.GetComponent<MeshFilter>().sharedMesh=l.sole.GetComponent<MeshFilter>().sharedMesh;
                Part(l.shoe,"Heel tab",accent,0,.16f,-.486f,.17f,.45f,.049f,PrimitiveType.Cube);
                l.thigh.GetComponent<MeshFilter>().sharedMesh=shorts;
                Part(l.shoe,"Laces",black,0,.369f,.041f,.48f,.142f,.35f).localRotation=Quaternion.Euler(25,0,0);
                Part(l.shoe,"Heel",black,0,.15f,-.34f,.77f,.65f,.24f);
                Part(l.sock,"Cuff",black,0,.813f,0,1.02f,.055f,1.02f,PrimitiveType.Cylinder);
                l.band=Part(player,"Wristband",accent,0,0,0,.073f,.029f,.073f,PrimitiveType.Cylinder);
                Part(l.shoe,"Side panel",black,sign*.367f,.01f,-.022f,.117f,.36f,.42f);
                Part(l.shoe,"Logo",accent,sign*.428f,.038f,-.012f,.018f,.12f,.23f,PrimitiveType.Cube);
                for(int row=0;row<5;row++)
                    Part(l.shoe,"Lace",jersey,0,.315f+.051f*row,.17f-.063f*row,.39f,.039f,.024f,PrimitiveType.Cube)
                        .localRotation=Quaternion.Euler(25,(row%2==0?1:-1)*7,0);
            }
            if(away)Dress(new PlayerCard{tag="LIN",kit=1,bat=1,build=1});
            racket=Joint(player,"Racket");
            Part(racket,"Handle",jersey,0,.018f,0,.034f,.098f,.034f,PrimitiveType.Cylinder);
            Part(racket,"Butt cap",black,0,-.076f,0,.041f,.007f,.041f,PrimitiveType.Cylinder);
            Part(racket,"Grip tape",accent,0,.10f,0,.036f,.006f,.036f,PrimitiveType.Cylinder);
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
        // Longitudinal shoe last. The heel cup sits higher than the toe box;
        // the outside forefoot flares to give lateral landings a broad base.
        static Mesh ShoeLast(int sign,bool sole){
            float[] z={-.5f,-.475f,-.42f,-.31f,-.18f,-.04f,.12f,.24f,.35f,.43f,.48f,.50f};
            float[] w={.02f,.24f,.36f,.39f,.37f,.38f,.45f,.48f,.45f,.34f,.2f,.02f};
            float[] h={.04f,.29f,.41f,.43f,.51f,.45f,.30f,.19f,.13f,.077f,.01f,-.05f};
            const int sides=24;
            var vertices=new Vector3[z.Length*sides];
            var uv=new Vector2[vertices.Length];
            var tris=new int[(z.Length-1)*sides*6];
            for(int i=0;i<z.Length;i++)for(int j=0;j<sides;j++){
                float angle=2*Mathf.PI*j/sides;
                float c=Mathf.Cos(angle),s=Mathf.Sin(angle);
                float power=sole?.32f:.64f;
                float u=Mathf.Sign(c)*Mathf.Pow(Mathf.Abs(c),power);
                float v=.5f+.5f*Mathf.Sign(s)*Mathf.Pow(Mathf.Abs(s),power);
                float x=u*w[i]*(sole?1.04f:1-.16f*v)-sign*.05f*Ease((z[i]-.2f)/.3f);
                float toe=Ease((z[i]-.27f)/.23f);
                float y=sole?Mathf.Lerp(-.50f,.18f,v)+.21f*toe:Mathf.Lerp(-.26f+.1f*toe,h[i],v);
                int k=i*sides+j;
                vertices[k]=new Vector3(x,y,z[i]);uv[k]=new Vector2(j/(float)sides,z[i]+.5f);
                if(i==0)continue;
                int n=i*sides+(j+1)%sides,t=(k-sides)*6;
                tris[t]=k-sides;tris[t+1]=n-sides;tris[t+2]=k;
                tris[t+3]=k;tris[t+4]=n-sides;tris[t+5]=n;
            }
            var mesh=new Mesh{name=sole?"Court outsole":"Court upper",vertices=vertices,uv=uv,triangles=tris};
            mesh.RecalculateNormals();return mesh;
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
        public void Ceremony(bool active){racket.gameObject.SetActive(!active);}
        public void Pose(Practice m,bool serving=false,float until=10,Vector3 outgoing=default,float? idleTime=null,CupPose? trophy=null,bool walk=false,float clap=-1,float salute=-1)
        {
            var pos=new Vector3((float)m.X,(float)m.Height,(float)m.Z);
            root.localPosition=(away||Remote)?new Vector3(-pos.x,pos.y,-pos.z):pos;
            Vector3 v=new Vector3((float)m.VX,0,(float)m.VZ);
            float move=Mathf.Clamp01(v.magnitude/(until==10?4:1.9f)),phase=(float)m.Stride;
            float jump=(float)m.Height;
            float handSide=left?-1:1;
            var direction=v.normalized;
            float gait=Ease(v.magnitude/2.25f)*(1-Ease(jump/.18f));
            float split=until==10 && m.Phase==Stage.Incoming && jump==0?
                Ease((float)m.Time/.11f)*(1-Ease(((float)m.Time-.11f)/.18f)):0;
            float absorb=Mathf.SmoothStep(0,1,1-Mathf.Abs((float)m.Jump-.645f)/.082f);
            var stroke=new StrokeMotion(m,pos,until,outgoing,serving);
            float prep=stroke.coil*stroke.high;
            float crouch=stroke.weight*Ease((1.59f-stroke.contact.y)/.84f)*(1-Ease(jump/.16f));
            float reachSide=Mathf.Clamp(stroke.contact.x,-.58f,.58f)*stroke.weight;
            float dip=prep*(1-stroke.extend)*.065f;
            Vector3 hips=new Vector3(reachSide*.29f,.865f+.036f*move*Mathf.Cos(2*phase)-crouch*.22f-absorb*.083f-dip,.01f);
            hips.x+=gait*.04f*Mathf.Sin(phase)+direction.x*gait*.025f;
            hips.z+=crouch*.105f;
            hips.y-=.058f*split+.04f*gait;
            float yaw=handSide*stroke.turn+(1-stroke.weight)*(v.x*5+move*9*Mathf.Sin(phase));
            var raise=trophy.GetValueOrDefault();
            if(trophy.HasValue)hips.y-=.044f*raise.dip;
            hip.localPosition=hips; hip.localRotation=Quaternion.Euler(0,yaw*.52f-handSide*stroke.extend*9,0);
            body.localPosition=hips+Vector3.up*.093f;
            body.localRotation=Quaternion.Euler(13-prep*22+v.z*2+25*crouch+absorb*8+stroke.weight*Ease(stroke.time/.18f)*12,yaw,-v.x*2+handSide*stroke.extend*stroke.high*14);
            if(trophy.HasValue)
                body.localRotation=Quaternion.Euler(6+6*raise.dip-12*raise.shrug,raise.centre.x*105,0);
            // Solve neck, sleeves and jersey from the same final chest transform.
            if(idleTime.HasValue){
                float t=idleTime.Value,breath=Mathf.Sin(t*6);
                body.localRotation*=Quaternion.Euler(-6+.45f*breath,2.5f*Mathf.Sin(t*2),-3);
                body.localPosition+=Vector3.up*.0025f*breath;
            }
            neck.localPosition=body.localPosition+body.localRotation*Vector3.up*.50f;
            head.localPosition=neck.localPosition+new Vector3(0,.133f,.028f);
            head.localRotation=Quaternion.Euler(-24*prep-13*stroke.high*stroke.extend,yaw*.17f+stroke.weight*stroke.yaw*.31f,0);
            if(m.Path!=null && m.Phase==Stage.Incoming){
                Vector3 toBall=World(m.Ball.P)-pos-head.localPosition;
                float look=Mathf.Clamp01(toBall.magnitude*1.4f);
                float pitch=-Mathf.Atan2(toBall.y,Mathf.Max(.65f,toBall.z))*Mathf.Rad2Deg;
                float aim=Mathf.Atan2(toBall.x,Mathf.Max(.65f,toBall.z))*Mathf.Rad2Deg;
                head.localRotation=Quaternion.Slerp(head.localRotation,
                    Quaternion.Euler(Mathf.Clamp(pitch,-39,29),Mathf.Clamp(aim,-50,50),0),look*.74f);
            }
            if(trophy.HasValue)head.localRotation=Quaternion.Euler(10-25*raise.lift,raise.centre.x*130,0);
            if(idleTime.HasValue)head.localRotation=Quaternion.Euler(-7,20+9*Mathf.Sin(idleTime.Value*2),3);
            for(int i=0;i<2;i++){
                var l=limbs[i];int sign=i*2-1;
                float cycle=Mathf.Repeat(phase/(2*Mathf.PI)+i*.5f,1);
                float stance=walk?.58f:Mathf.Lerp(.54f,.37f,move);
                float flight=Mathf.Clamp01((cycle-stance)/(1-stance));
                float step=cycle<stance?1-2*cycle/stance:Mathf.SmoothStep(-1,1,flight);
                float lift=Mathf.Sin(Mathf.PI*flight)*gait;
                float halfStep=until==10?Mathf.PI/4.3f*stance:(.41f+.119f*v.magnitude)*stance;
                float lateral=Mathf.Abs(direction.x);
                float baseWidth=Mathf.Lerp(.235f,.12f+.115f*lateral,gait);
                float lead=sign*handSide;
                var foot=new Vector3(sign*(baseWidth+.046f*split),.105f+lift*(walk?.074f:.136f)+jump*(lead<0?.34f:.14f),
                    -.048f*lead+lead*(crouch*.56f-jump*.63f-prep*.21f));
                foot+=direction*step*(halfStep*gait*(1-.72f*crouch));
                foot.x=sign*Mathf.Max(.062f,sign*foot.x);
                if(sign*reachSide>0)foot.x+=reachSide*.39f;
                foot=plants[i].Place(pos,foot,cycle,stance,m,
                    until==10 && !walk && !idleTime.HasValue && jump==0 && m.Jump>.68 && gait>.18f && crouch<.18f);
                step*=move;
                var root=hips+hip.localRotation*new Vector3(sign*.108f,0,0);
                // Horizontal reach is limited by the remaining length after vertical drop.
                var flat=new Vector2(foot.x-root.x,foot.z-root.z);
                float maxFlat=Mathf.Sqrt(Mathf.Max(.03f,.858f*.858f-(foot.y-root.y)*(foot.y-root.y)));
                flat=Vector2.ClampMagnitude(flat,maxFlat);
                foot.x=root.x+flat.x;foot.z=root.z+flat.y;
                Vector3 kneePole=new Vector3(sign*.38f+direction.x*gait*.48f,0,1);
                Vector3 knee=Bend(root,foot,.433f,kneePole);
                l.legSkin.Fit(root,knee,foot,kneePole,Mathf.Clamp01(move*.56f+crouch+absorb));
                Bone(l.thigh,root,Vector3.Lerp(root,knee,.61f),away?.18f:.172f);
                l.sock.localRotation=Quaternion.FromToRotation(Vector3.up,knee-foot);
                l.sock.localPosition=Vector3.Lerp(foot,knee,.23f);
                float cuff=.105f;
                l.sock.localScale=new Vector3(cuff,(knee-foot).magnitude*.245f,cuff);
                l.shoe.localPosition=foot+new Vector3(0,-.021f,.046f);
                float toe=lift*(walk?13:22)*Mathf.Cos(flight*Mathf.PI);
                l.shoe.localRotation=l.sole.localRotation=Quaternion.Euler(toe+18*jump,
                    sign*(12+split*6)+direction.x*gait*22+handSide*prep*28,0);
                l.sole.localPosition=l.shoe.localPosition-l.shoe.localRotation*Vector3.up*.051f;
                Vector3 shoulder=body.localPosition+body.localRotation*new Vector3(.213f*sign,.405f,0);
                bool hitting=i==(left?0:1);
                if(hitting)shoulder+=stroke.extend*new Vector3(0,.054f*stroke.high,.063f);
                Vector3 hand=shoulder+new Vector3(.136f*sign,-.207f-move*.084f,.394f+step*.152f);
                if(hitting){
                    float postMargin=.043f*Ease((Mathf.Max(Mathf.Abs(pos.x),Mathf.Abs((float)m.Contact.X))-1.55f)/.42f);
                    if(left){
                        var mirrored=stroke;
                        mirrored.normal.x*=-1;mirrored.contact.x*=-1;
                        shoulder.x*=-1;hand.x*=-1;
                        mirrored.Swing(shoulder,ref hand,racket,-pos.z,postMargin);
                        shoulder.x*=-1;hand.x*=-1;
                        var q=racket.localRotation;
                        racket.localRotation=new Quaternion(q.x,-q.y,-q.z,q.w);
                        racket.localPosition=hand;
                    }else stroke.Swing(shoulder,ref hand,racket,-pos.z,postMargin);
                }
                else if(serving)hand=Vector3.Lerp(new Vector3(left?.045f:-.045f,1.19f,until==10?.41f:.65f),hand,until==10?0:Ease((stroke.time+.17f)/.17f));
                else {
                    var guide=new Vector3(-handSide*.12f,.36f,.41f);
                    hand=Vector3.Lerp(hand,shoulder+guide,prep);
                    hand+=new Vector3(-handSide*.23f*crouch,-.09f*stroke.extend,-.41f*crouch-.23f*stroke.extend);
                }
                if(walk){
                    hand=shoulder+new Vector3(sign*.105f,-.54f,.08f-step*.32f);
                    if(hitting){
                        racket.localPosition=hand;
                        racket.localRotation=Quaternion.Euler(109,sign*31,0);
                    }
                }
                if(clap>=0)hand=new Vector3(sign*(.05f+.105f*(1+Mathf.Sin(clap*15))*.5f),1.29f,.43f);
                if(salute>=0 && hitting)hand=Vector3.Lerp(hand,new Vector3(sign*.36f,1.94f,.17f),salute);
                var pole=new Vector3(sign*(.68f+prep*.62f),-1+prep*.71f,-.45f-.57f*prep);
                if(trophy.HasValue){
                    hand=raise.Grip(sign);
                    shoulder+=new Vector3(-sign*.018f,.085f,.065f)*raise.shrug;
                    pole=new Vector3(sign*.83f,-1+.84f*raise.lift,-.44f+.83f*raise.lift);
                }
                Vector3 elbow=Bend(shoulder,hand,.322f,pole);
                if(trophy.HasValue)Debug.Assert((hand-shoulder).sqrMagnitude<.64f*.64f,"Cup grip outside bent arm reach");
                elbows[i]=elbow;
                l.armSkin.Fit(shoulder,elbow,hand,pole,hitting?stroke.extend:prep);
                l.shoulderPanel.Fit(shoulder,elbow);
                l.band.localPosition=Vector3.Lerp(elbow,hand,.82f);
                l.band.localRotation=Quaternion.FromToRotation(Vector3.up,hand-elbow);
                l.hand.localPosition=hand;
                l.hand.localRotation=trophy.HasValue?raise.rotation*Quaternion.Euler(0,-sign*90,0):clap>=0?Quaternion.Euler(0,-sign*90,0):hitting?racket.localRotation:Quaternion.Euler(0,yaw,0);
            }
            knit?.Fit(elbows[0],elbows[1],phase,move);
            if(model!=null){
                float breath=serving?Ease((until-.22f)/.4f):0;
                head.localRotation*=Quaternion.Euler(breath*(3+4*Mathf.Sin(until*3)),breath*4*Mathf.Sin(until*2.7f),0);
                float clock=idleTime??(float)m.Clock;
                float blink=1-Ease(Mathf.Abs(Mathf.Repeat(clock+(away?1.31f:.37f),4.38f)-.17f)/.085f);
                model.Fit(m.Phase==Stage.Incoming?0:blink);
            }
        }
        }
    }
}
