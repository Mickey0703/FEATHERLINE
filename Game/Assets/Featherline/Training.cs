using System;
using UnityEngine;

namespace Featherline
{
    public sealed partial class CourtView
    {
        Practice practice=new Practice();
        bool lab,paused,broadcast,assists=true,verify;
        double lag;
        Transform rig,feedRing,aimRing,feeder;
        Vector3 lastMouse;
        Vector2 aim=new Vector2(0,5.75f);
        bool manual;
        float impact;
        AudioSource speaker;
        AudioClip strike,launch;
        Font ui;
        readonly string[] drills={"定点喂球","四角步法","随机落点"};
        readonly string[] strokes={"高远球","吊球","进攻球"};

        Transform Ring(string label,Material mat,float radius)
        {
            Transform root=Joint(rig,label);
            for(int i=0;i<28;i++){
                float angle=i*Mathf.PI/14;
                Transform t=Part(root,label,mat,radius*Mathf.Sin(angle),0,radius*Mathf.Cos(angle),radius*.212f,.009f,.032f,PrimitiveType.Cube);
                t.localRotation=Quaternion.Euler(0,i*360f/28,0);
            }
            return root;
        }
        AudioClip Tap(float freq,float duration)
        {
            int n=(int)(duration*44100);
            float[] data=new float[n];
            System.Random random=new System.Random(8);
            for(int i=0;i<n;i++){
                float t=i/44100f;
                data[i]=(float)((random.NextDouble()-.5)*.82*Math.Exp(-150*t)+(.22*Math.Sin(6.283*freq*t)+.14*Math.Sin(10*freq*t))*Math.Exp(-38*t));
            }
            var clip=AudioClip.Create("String contact",n,1,44100,false);
            clip.SetData(data,0);return clip;
        }
        void SetupTraining()
        {
            verify=Array.IndexOf(Environment.GetCommandLineArgs(),"--training-test")>=0;
            ui=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","Arial"},22);
            eye.gameObject.AddComponent<AudioListener>();
            speaker=gameObject.AddComponent<AudioSource>();
            strike=Tap(782,.16f);launch=Tap(371,.11f);
            CreatePlayer();
            rig=Joint(transform,"Feeder and markers");
            feeder=Joint(rig,"Machine");
            var graphite=Surface(0x142124);var shell=Surface(0xA8BEB7);var lit=Ink(0xC0F75B);
            Part(feeder,"Base",graphite,0,.09f,4.85f,.86f,.16f,.65f,PrimitiveType.Cube);
            Part(feeder,"Pedestal",shell,0,.79f,4.85f,.165f,.71f,.165f,PrimitiveType.Cylinder);
            Part(feeder,"Feeder",graphite,0,1.57f,4.85f,.67f,.60f,.51f,PrimitiveType.Cube);
            Part(feeder,"Magazine",shell,0,1.94f,4.87f,.48f,.17f,.48f,PrimitiveType.Cylinder);
            Part(feeder,"Status",lit,0,1.49f,4.589f,.45f,.037f,.015f,PrimitiveType.Cube);
            Part(feeder,"Outlet",shell,0,1.77f,4.58f,.22f,.1f,.22f,PrimitiveType.Cylinder).localRotation=Quaternion.Euler(90,0,0);
            var ice=Ink(0x8CE6FF);
            // Keep the bright shuttle readable against a dark, enclosed upper bowl.
            var wall=Surface(0x081518);
            var beam=Surface(0x14292A);
            var strip=Ink(0x64887C);
            Box("Back wall",wall,0,6.3f,12,32,16,.24f);
            Box("Roof",wall,0,12,1,30,.1f,30).GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach(int d in new[]{-1,1}){
                Box("Side wall",wall,d*11,6,0,.4f,15,25);
                for(int n=-4;n<=4;n++){
                    Box("Column",beam,d*10.62f,5,n*2.6f,.37f,11,.2f);
                    Box("Light",strip,d*10.4f,4,n*2.6f,.08f,.05f,2.46f);
                    if(d>0)Box("Rafter",beam,0,11.6f,n*2.6f,22,.46f,.24f).GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    Box("Ceiling lights",ice,d*4.5f,11.29f,n*2.6f,3.2f,.05f,.2f).GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                for(int n=0;n<3;n++)
                    Box("Corner mark",lit,d*7.2f+n*.35f,3.45f,10.38f,.2f,1.4f,.026f).transform.localRotation=Quaternion.Euler(0,0,-21);
            }
            feedRing=Ring("Landing",ice,.46f);
            aimRing=Ring("Aim",lit,.285f);
            arc.positionCount=0;arc.widthMultiplier=.025f;target.gameObject.SetActive(false);
            for(int i=-5;i<=5;i++){
                Box("Light rail",ice,2*i,5.82f,10.41f,1.84f,.045f,.05f);
                Box("Vertical slat",graphite,2*i+.95f,3.5f,10.42f,.08f,4.85f,.09f);
            }
            for(int j=0;j<2;j++)for(int i=0;i<6;i++){
                float a=(j==0?-1:1)*(6+i*.72f);
                Box("Seats",Surface(i%2==0?0x112B26:0x183630),a,.42f+i*.24f,0,.39f,.5f,20);
            }
            RenderSettings.ambientLight=new Color(.43f,.45f,.45f);
            lastMouse=Input.mousePosition;
            Pose();SetCamera(true);DrawBall();
            if(verify){Application.runInBackground=true;StartCoroutine(CheckTraining());}
            else SetupMatch();
        }
        void SwitchLab()
        {
            lab=!lab;player.gameObject.SetActive(!lab);rig.gameObject.SetActive(!lab);
            opponent.root.gameObject.SetActive(!lab && singles);
            target.gameObject.SetActive(lab);shuttle.gameObject.SetActive(true);
            if(lab){SetView();Rebuild();}
            else if(singles)Present(true);
            else {SetCamera(true);DrawBall();}
        }
        void SetCamera(bool snap)
        {
            var m=practice;
            Vector3 ball=singles && duel.State==RallyState.Serve?HeldBall():World(m.Phase==Stage.Rest?m.Path.Last.P:m.Ball.P);
            float rear=(float)m.Z;
            Vector3 dest=broadcast?new Vector3(0,7.2f,-14f):
                new Vector3((float)m.X*.74f+.64f,2.72f,Mathf.Min(-7.75f,rear-4.45f));
            Transform cam=eye.transform;
            float ease=snap?1:1-Mathf.Exp(-Time.unscaledDeltaTime*10);
            cam.position=Vector3.Lerp(cam.position,dest,ease);
            Vector3 foot=player.position-cam.position;
            Vector3 rel=ball-cam.position;
            float low=Mathf.Atan2(-cam.position.y,Mathf.Max(1,foot.z))*Mathf.Rad2Deg;
            float high=Mathf.Atan2(rel.y,Mathf.Max(1,rel.z))*Mathf.Rad2Deg;
            // Get ahead of the rising shuttle without losing sight of the player's feet.
            if(m.Path!=null && m.Phase!=Stage.Rest){
                Vector3 v=World(m.Path.At(m.Time+.24).P)-cam.position;
                high=Mathf.Max(high,Mathf.Atan2(v.y,Mathf.Max(1,v.z))*Mathf.Rad2Deg);
            }
            high=Mathf.Max(high,broadcast?0:8);
            low=Mathf.Min(low,broadcast?-44:-28);
            float pitch=(high+low)*.5f-3.8f;
            float yaw=Mathf.Atan2(-cam.position.x,3-cam.position.z)*Mathf.Rad2Deg;
            float desired=Mathf.Max(broadcast?60:61,high-low+18);
            float current=Mathf.Lerp(eye.fieldOfView,desired,ease);
            eye.fieldOfView=Mathf.Max(current,high-low+14);
            cam.rotation=Quaternion.Slerp(cam.rotation,Quaternion.Euler(-pitch,yaw,0),ease);
            // Fit wide, high feeds and court corners on narrow screens as well.
            float need=Mathf.Max(Fit(rel),Fit(foot));
            need=Mathf.Max(need,Fit(new Vector3(-2.59f,0,.1f)-cam.position));
            need=Mathf.Max(need,Fit(new Vector3(2.59f,0,.1f)-cam.position));
            eye.fieldOfView=Mathf.Max(eye.fieldOfView,2*Mathf.Atan(need*1.13f)*Mathf.Rad2Deg);
        }
        float Fit(Vector3 delta)
        {
            Vector3 v=eye.transform.InverseTransformDirection(delta);
            return Mathf.Max(Mathf.Abs(v.x)/eye.aspect,Mathf.Abs(v.y)*(v.y<0?1.21f:1.03f))/Mathf.Max(1,v.z);
        }
        void DrawBall()
        {
            var m=practice;
            Sample sample=m.Phase==Stage.Rest?m.Path.Last:m.Ball;
            shuttle.gameObject.SetActive(m.Phase!=Stage.Ready);
            shuttle.position=World(sample.P);
            shuttle.forward=World(sample.V);
            feedRing.gameObject.SetActive(assists && m.Phase==Stage.Incoming);
            feedRing.position=World(m.Landing)+Vector3.up*.025f;
            aimRing.gameObject.SetActive(assists);
            aimRing.position=new Vector3(aim.x,.023f,aim.y);
            int n=m.Phase==Stage.Incoming||m.Phase==Stage.Returning?15:0;
            arc.positionCount=n;
            for(int i=0;i<n;i++)arc.SetPosition(i,World(m.Path.At(m.Time-i*.006).P));
        }
        void Advance(double dt,float h,float f,bool sprint)
        {
            lag+=dt;
            while(lag>=Practice.Tick){
                Stage before=practice.Phase;
                practice.Step(h,f,sprint);lag-=Practice.Tick;
                if(before!=practice.Phase){
                    if(practice.Phase==Stage.Returning){speaker.PlayOneShot(strike);impact=.044f;}
                    if(practice.Phase==Stage.Incoming)speaker.PlayOneShot(launch,.58f);
                }
            }
            Pose();SetCamera(false);DrawBall();
        }
        void SetDrill(Drill d)
        {
            practice=new Practice{Mode=d};lag=0;paused=false;manual=false;impact=0;aim=new Vector2(0,5.75f);
            Pose();SetCamera(true);DrawBall();
        }
        void Choose(Shot s)
        {
            if(!manual)aim.y=s==Shot.Drop?1.85f:5.75f;
            practice.Request(s,aim.x,aim.y);
        }
        void ReadAim()
        {
            Vector3 mouse=Input.mousePosition;
            if((mouse-lastMouse).sqrMagnitude>2){
                lastMouse=mouse;
                Ray ray=eye.ScreenPointToRay(mouse);float t;
                manual=false;
                if(new Plane(Vector3.up,0).Raycast(ray,out t)){
                    Vector3 p=ray.GetPoint(t);
                    if(p.z>0 && p.z<8 && Mathf.Abs(p.x)<3.6f){
                        manual=true;aim=new Vector2(Mathf.Clamp(p.x,-3.05f,3.05f),Mathf.Clamp(p.z,.45f,7.15f));
                    }
                }
                if(!manual)aim=new Vector2(0,5.75f);
            }
        }
        void Train()
        {
            if(verify)return;
            if(Input.GetKeyDown(KeyCode.Escape))Application.Quit();
            if(Input.GetKeyDown(KeyCode.P))paused=!paused;
            if(Input.GetKeyDown(KeyCode.Tab)){broadcast=!broadcast;SetCamera(true);}
            if(Input.GetKeyDown(KeyCode.H)){assists=!assists;DrawBall();}
            if(Input.GetKeyDown(KeyCode.R))SetDrill(practice.Mode);
            for(int i=0;i<3;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))SetDrill((Drill)i);
            if(paused)return;
            ReadAim();
            if(Input.GetMouseButtonDown(0))Choose(Shot.Smash);
            if(Input.GetMouseButtonDown(1))Choose(Shot.Clear);
            if(Input.GetKeyDown(KeyCode.Q)||Input.GetMouseButtonDown(3))Choose(Shot.Drop);
            if(Input.GetKeyDown(KeyCode.Space))practice.Leap();
            float h=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
            float f=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
            if(impact>0){impact-=Time.unscaledDeltaTime;return;}
            Advance(Math.Min(.05,Time.deltaTime)*.85,h,f,Input.GetKey(KeyCode.LeftShift));
        }
        void OnApplicationFocus(bool focused){if(!focused && !verify && !lab && practice!=null && (singles||practice.Attempts>0))paused=true;}

        GUIStyle txt;
        void Words(float x,float y,float width,string text,int size,Color color,TextAnchor anchor=TextAnchor.MiddleLeft)
        {
            txt.fontSize=size;txt.normal.textColor=color;txt.alignment=anchor;
            GUI.Label(new Rect(x,y,width,size*1.6f),text,txt);
        }
        static void Fill(float x,float y,float w,float h,Color color)
        {
            GUI.color=color;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
        }
        void TrainingHud()
        {
            if(Event.current.type!=EventType.Repaint)return;
            if(txt==null)txt=new GUIStyle(GUI.skin.label){font=ui,fontStyle=FontStyle.Bold};
            var m=practice;
            float s=Mathf.Min(Screen.width/1440f,Screen.height/900f),w=Screen.width/s,h=Screen.height/s;
            GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));
            Color lime=new Color32(195,251,75,255),dim=new Color32(186,205,198,255),bg=new Color32(7,21,17,228);
            Fill(24,23,292,86,bg);Fill(24,23,5,86,lime);
            Words(44,30,265,"FEATHERLINE    /    02",17,lime);
            Words(44,58,260,drills[(int)m.Mode]+"    "+(broadcast?"转播视角":"跟随视角"),21,Color.white);
            Fill(w-340,23,316,86,bg);
            string[] labels={"回球入界","连续入界","最佳连击"};
            int[] counts={m.In,m.Streak,m.Best};
            for(int i=0;i<3;i++){
                Words(w-339+i*104,29,104,labels[i],15,dim,TextAnchor.MiddleCenter);
                Words(w-339+i*104,50,104,counts[i].ToString("00"),30,i==1?lime:Color.white,TextAnchor.MiddleCenter);
            }
            string msg=m.Phase==Stage.Ready?"准备接球":m.Phase==Stage.Rest?
                (!m.Returned?"未接到球":m.Path.Result==Verdict.In?"界内  +1":m.Path.Result==Verdict.Net?"下网":"界外"):
                m.Phase==Stage.Returning?strokes[(int)m.Stroke]:m.Armed.HasValue?"已引拍":m.Reached?"现在击球":"移向蓝圈";
            if(paused)msg="已暂停    P  继续";
            if(assists || paused || m.Phase==Stage.Rest){
                bool hot=m.Reached&&!paused;
                Fill(24,h-154,212,45,hot?lime:bg);
                Words(24,h-150,212,msg,22,hot?bg:Color.white,TextAnchor.MiddleCenter);
            }
            Fill(0,h-78,w,78,bg);
            Words(0,h-73,w,"WASD  移动      Shift  加速      空格  起跳          左键  进攻      右键  高远      Q  吊球          鼠标瞄准对方场地",19,Color.white,TextAnchor.MiddleCenter);
            Words(0,h-38,w,"1 定点     2 四角     3 随机       Tab 视角     H 提示     R 重置     P 暂停     F1 单打     F2 飞行测试     Esc 退出",16,dim,TextAnchor.MiddleCenter);
        }
    }
}
