using System;
using UnityEngine;

namespace FeatherLine
{
    // First court for comparing the exact same shot in the Windows viewer and in 3D.
    public sealed partial class CourtView : MonoBehaviour
    {
        public Shader courtShader;
        public Shader lineShader;
        Camera eye;
        Transform shuttle, target;
        LineRenderer arc;
        Flight flight;
        Shot shot;
        double x=-1.45, z=5.7, power=1;
        float elapsed, rate=1;
        bool running, side;
        readonly string[] names={"CLEAR","DROP","SMASH"};
        readonly double[] depths={5.7,1.65,4.9};

        Material Surface(int rgb,float gloss=0.18f)
        {
            var m=new Material(courtShader);
            m.color=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            m.SetFloat("_Smoothness",gloss);
            return m;
        }
        GameObject Piece(string label,Material mat,Vector3 position,Vector3 scale,PrimitiveType kind=PrimitiveType.Cube)
        {
            GameObject go=GameObject.CreatePrimitive(kind);
            go.name=label;
            go.transform.SetParent(transform,false);
            go.transform.position=position;
            go.transform.localScale=scale;
            go.GetComponent<Renderer>().sharedMaterial=mat;
            Destroy(go.GetComponent<Collider>());
            return go;
        }
        GameObject Box(string name,Material mat,float a,float h,float b,float width,float height,float depth)
        {
            return Piece(name,mat,new Vector3(a,h,b),new Vector3(width,height,depth));
        }
        static Vector3 World(V3 v){return new Vector3((float)v.X,(float)v.Y,(float)v.Z);}
        void NetBinding(Material white,Material metal){
            // Sample the same curve used to decide tape contacts. Each section is a
            // continuous closed profile so the top edge has no visible stair steps.
            const int segments=80;
            var vertices=new Vector3[(segments+1)*4];
            var triangles=new int[segments*24];
            for(int i=0;i<=segments;i++){
                float x=6.10f*i/segments-3.05f,y=(float)Flight.Tape(x);
                for(int j=0;j<4;j++){
                    int k=i*4+j;
                    vertices[k]=new Vector3(x,j<2?y:y-.04f,(j==0 || j==3)?-.006f:.006f);
                    if(i==0)continue;
                    int n=i*4+(j+1)%4,t=(i-1)*24+6*j;
                    triangles[t]=k-4;triangles[t+1]=n-4;triangles[t+2]=k;
                    triangles[t+3]=k;triangles[t+4]=n-4;triangles[t+5]=n;
                }
            }
            var mesh=new Mesh{name="Tensioned tape",vertices=vertices,triangles=triangles};
            mesh.RecalculateNormals();
            var tape=Joint(transform,"Tape").gameObject;
            tape.AddComponent<MeshFilter>().sharedMesh=mesh;
            tape.AddComponent<MeshRenderer>().sharedMaterial=white;
            var cable=Surface(0x192032,.39f);
            Box("Bottom cord",cable,0,.761f,0,6.1f,.009f,.009f);
            foreach(int d in new[]{-1,1}){
                Box("Net binding",cable,3.015f*d,1.14f,0,.025f,.76f,.015f);
                for(int i=0;i<6;i++)Box("Net tie",white,d*3.046f,.773f+.143f*i,0,.084f,.008f,.065f);
                Box("Tensioner",metal,d*3.104f,1.29f,0,.068f,.095f,.081f);
                Box("Post cap",cable,d*3.05f,1.553f,0,.066f,.014f,.066f);
            }
        }
        void Start()
        {
            Application.targetFrameRate=120;
            QualitySettings.vSyncCount=0;
            eye=new GameObject("Baseline").AddComponent<Camera>();
            eye.clearFlags=CameraClearFlags.SolidColor;
            eye.backgroundColor=new Color32(9,20,16,255);
            eye.nearClipPlane=.05f;eye.farClipPlane=100;
            SetView();
            var light=new GameObject("Court flood").AddComponent<Light>();
            light.type=LightType.Directional;
            light.transform.rotation=Quaternion.Euler(66,28,0);
            light.shadows=LightShadows.Soft;
            light.intensity=.83f;
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.28f,.33f,.30f);
            Material white=Surface(0xF4FAF5),lime=Surface(0xC2F94F),slate=Surface(0x10251F);
            Material mesh=Surface(0x1B3027),metal=Surface(0xF2B852);
            Box("Surround",slate,0,-.105f,0,40,.12f,45);
            Box("Mat",Surface(0x07563D),0,-.024f,0,7.1f,.048f,14.5f);
            var dark=Surface(0x071511);
            var bright=new Material(lineShader){ color=new Color32(187,239,78,255) };
            var featherWhite=new Material(lineShader){ color=Color.white*1.55f };
            foreach(int d in new[]{-1,1})
            {
                foreach(float a in new[]{2.57f,3.03f})Box("Sideline",white,d*a,.002f,0,.04f,.004f,13.4f);
                foreach(float b in new[]{2f,5.92f,6.68f})Box("Baseline",white,0,.003f,d*b,6.1f,.004f,.04f);
                Box("Service",white,0,.003f,4.34f*d,.04f,.004f,4.68f);
                Box("Post",metal,d*3.05f,.775f,0,.055f,1.55f,.055f);
                Box("Base",metal,d*3.05f,.055f,0,.2f,.11f,.44f);
                for(int i=0;i<7;i++){
                    Box("Stand",slate,d*(6+i*.72f),i*.24f-.08f,0,.74f,.5f,24);
                    Box("Trim",mesh,d*(5.62f+i*.72f),i*.24f+.12f,0,.02f,.06f,24);
                }
                if(d>0){
                    Box("Arena",dark,0,3,11,26,6,1);
                    Box("Ribbon",bright,0,2.4f,10.49f,22,.045f,.03f);
                    for(int j=-5;j<=5;j++)
                        Box("Panel",mesh,j*2,.76f,10.46f,1.93f,1.42f,.04f);
                }
            }
            var net=new Material(Resources.Load<Shader>("Weave"));
            Piece("Knotted net",net,new Vector3(0,1.15f,0),new Vector3(6.1f,.78f,1),PrimitiveType.Quad);
            NetBinding(white,metal);
            target=Piece("Aim",lime,Vector3.zero,new Vector3(.4f,.007f,.4f),PrimitiveType.Cylinder).transform;
            shuttle=Piece("Cork",featherWhite,Vector3.zero,Vector3.one*.126f,PrimitiveType.Sphere).transform;
            for(int i=0;i<12;i++){
                var feather=Piece("Feather",featherWhite,Vector3.zero,Vector3.one,PrimitiveType.Cube).transform;
                feather.SetParent(shuttle,false);
                Quaternion yaw=Quaternion.Euler(0,0,30*i);
                feather.localPosition=yaw*new Vector3(.52f,0,-.97f);
                feather.localRotation=yaw*Quaternion.Euler(0,-16,0);
                feather.localScale=new Vector3(.043f,.22f,1.32f);
            }
            arc=gameObject.AddComponent<LineRenderer>();
            arc.sharedMaterial=bright;
            arc.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            arc.widthMultiplier=.046f;
            SetupTraining();
            string[] args=Environment.GetCommandLineArgs();
            probeHost=Array.IndexOf(args,"--friend-host-check")>=0;
            probeRoom=probeHost || Array.IndexOf(args,"--friend-guest-check")>=0;
            if(probeRoom){verify=true;Application.runInBackground=true;}
            StartUI();
            InitRoster(args);
            InitCampusCheck(args);
            InitTourCheck(args);
            if(Array.IndexOf(args,"--rally-check")>=0){verify=true;Application.runInBackground=true;StartCoroutine(CheckRallyUpdate());}
            if(Array.IndexOf(args,"--line-check")>=0){verify=true;Application.runInBackground=true;StartCoroutine(CheckLines());}
            if(Array.IndexOf(args,"--broadcast-check")>=0){verify=true;Application.runInBackground=true;StartCoroutine(BroadcastCheck());}
            if(Array.IndexOf(args,"--movement-check")>=0){verify=true;Application.runInBackground=true;StartCoroutine(CheckMovement());}
            if(probeRoom)StartCoroutine(RoomProbe());
            InitFeature();
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"--arc-audio-check")>=0)StartCoroutine(AudioCheck());
            if(Array.IndexOf(args,"--transition-check")>=0)StartCoroutine(TransitionCheck());
            if(profileTest)StartCoroutine(CheckPreview());
        }
        void Capture(string name)
        {
            FootShadows();PaintUI();Canvas.ForceUpdateCanvases();
            var buffer=RenderTexture.GetTemporary(Screen.width,Screen.height,24);
            var previous=RenderTexture.active;
            eye.targetTexture=buffer;
            Canvas.ForceUpdateCanvases();
            eye.Render();
            RenderTexture.active=buffer;
            Texture2D photo=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            photo.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
            photo.Apply();
            eye.targetTexture=null;
            RenderTexture.active=previous;
            RenderTexture.ReleaseTemporary(buffer);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath,"../"+name+".png"),photo.EncodeToPNG());
            Destroy(photo);
            Debug.Log("COURT_PREVIEW_OK "+Screen.width+"x"+Screen.height);
        }
        void RenderShuttle(Flight path,Sample sample,float rest)
        {
            Vector3 p=World(sample.P),v=World(sample.V);
            Vector3 axis=v.normalized;
            if(path.Spinning && rest<0){
                float u=Mathf.Clamp01((float)sample.Time/.32f);
                Vector3 side=Vector3.Cross(axis,Vector3.up).normalized;
                axis=Quaternion.AngleAxis(360f*u*(2-u),side)*axis;
            }
            if(path.NetContact.HasValue){
                Sample contact=path.NetContact.Value;
                float t=(float)(sample.Time-contact.Time);
                if(t>=0)axis=Vector3.Slerp(World(contact.V).normalized,axis,Mathf.SmoothStep(0,1,t/.105f));
            }
            if(rest>=0){
                // First ground contact decides the point. A small cork bounce and tumble are visual only.
                float speed=Mathf.Min(1.05f,Mathf.Abs(v.y)*.14f);
                float airtime=2*speed/9.81f;
                float dt=Mathf.Min(rest,airtime);
                p.y=.063f+Mathf.Max(0,speed*dt-4.905f*dt*dt);
                Vector3 slide=Vector3.ProjectOnPlane(v,Vector3.up);
                p+=Vector3.ClampMagnitude(slide*.08f,.86f)*(.13f*(1-Mathf.Exp(-rest/.13f)));
                Vector3 final=slide.sqrMagnitude>.01f?slide.normalized:Vector3.right;
                axis=Vector3.Slerp(axis,(final+Vector3.down*.13f).normalized,Mathf.SmoothStep(0,1,rest/.26f));
            }
            p.y=Mathf.Max(p.y,.063f);
            shuttle.position=p;
            shuttle.forward=axis;
        }
        void SetView()
        {
            eye.transform.position=side?new Vector3(9.35f,5.4f,0):new Vector3(0,6.1f,-13);
            eye.transform.LookAt(new Vector3(0,side?3.35f:1.95f,0));
            eye.fieldOfView=side?64:56;
        }
        void Rebuild()
        {
            flight=Flight.Aim(shot,x,z,power);
            target.position=new Vector3((float)x,.018f,(float)z);
            arc.positionCount=flight.Path.Count;
            for(int i=0;i<flight.Path.Count;i++)arc.SetPosition(i,World(flight.Path[i].P));
            elapsed=0;running=true;
        }
        void Update()
        {
            if(testingAudio || FeatureInput())return;
            if(page==Page.Room || link!=null){RoomUpdate();return;}
            if(!verify && page==Page.Play && singles && duel.Show!=Segment.Live){
                DirectShow(true);return;
            }
            if(!verify && page==Page.Play && singles)CycleStats();
            if(!verify && FilmInput())return;
            if(UIInput())return;
            if(!touring && !campusPlay && Input.GetKeyDown(KeyCode.F2))SwitchLab();
            if(!lab){
                if(!verify && !touring && !campusPlay && Input.GetKeyDown(KeyCode.F1))SetSingles(!singles);
                if(singles)PlaySingles();else Train();
                return;
            }
            if(running)elapsed+=Time.deltaTime*rate;
            Sample s=flight.At(elapsed);
            RenderShuttle(flight,s,elapsed-(float)flight.Last.Time);
            if(elapsed>=flight.Last.Time+.5)running=false;
        }
        void OnGUI()
        {
            if(!lab || page!=Page.Play)return;
            if(flight==null)return;
            Event e=Event.current;
            if(e.type==EventType.KeyDown){
                if(e.keyCode>=KeyCode.Alpha1 && e.keyCode<=KeyCode.Alpha3){
                    shot=(Shot)((int)e.keyCode-(int)KeyCode.Alpha1);
                    z=depths[(int)shot];x=shot==Shot.Drop?1.25:-1.45;power=1;Rebuild();
                }
                if(e.keyCode==KeyCode.Space)Rebuild();
                if(e.keyCode==KeyCode.S){rate=rate==1?.32f:1;Rebuild();}
                if(e.keyCode==KeyCode.Tab){side=!side;SetView();}
                if(e.keyCode==KeyCode.Escape)SwitchLab();
            }
            if(e.type==EventType.ScrollWheel){
                power=Math.Max(.7,Math.Min(1.3,power-.05*Math.Sign(e.delta.y)));Rebuild();
            }
            if(e.type==EventType.MouseDown && e.button==0){
                Ray ray=eye.ScreenPointToRay(new Vector3(e.mousePosition.x,Screen.height-e.mousePosition.y,0));
                float hit;
                if(new Plane(Vector3.up,Vector3.zero).Raycast(ray,out hit)){
                    Vector3 p=ray.GetPoint(hit);
                    if(Math.Abs(p.x)<4 && p.z>0 && p.z<9){x=p.x;z=p.z;Rebuild();}
                }
            }
            GUI.Box(new Rect(16,16,320,94),"FeatherLine    /    FLIGHT LAB");
            GUI.Label(new Rect(32,44,300,30),string.Format("{0}    {1:P0}    {2:F0} km/h    {3}",names[(int)shot],power,
                flight.Path[0].V.Norm*3.6,elapsed<flight.Last.Time?"":flight.Result.ToString().ToUpperInvariant()));
            GUI.Label(new Rect(32,73,294,28),string.Format("Peak {0:F2} m    Net {1:F2} m    {2:F2} s",flight.Peak,flight.Clearance,flight.Last.Time));

        }
    }
}
