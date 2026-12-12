using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;

namespace Featherline
{
    public sealed partial class CourtView
    {
        // Ring sections give clothing, muscles and silhouettes different tapers.
        static Mesh Sections(string name,Vector3[] sections,int sides=20)
        {
            List<Vector3> v=new List<Vector3>(); List<Vector2> uv=new List<Vector2>(); List<int> idx=new List<int>();
            for(int i=0;i<sections.Length;i++){
                var r=sections[i];
                for(int j=0;j<sides;j++){
                    float a=j*2*Mathf.PI/sides;
                    float fold=name=="Shirt"?1+.014f*Mathf.Sin(9*a+3*r.x):1;
                    v.Add(new Vector3(r.y*Mathf.Sin(a)*fold,r.x,r.z*Mathf.Cos(a)*fold));
                    uv.Add(new Vector2(j/(float)sides,i/(float)sections.Length));
                    if(i==0)continue;
                    int k=i*sides+j,t=i*sides+(j+1)%sides;
                    idx.Add(k-sides);idx.Add(t-sides);idx.Add(k);
                    idx.Add(k);idx.Add(t-sides);idx.Add(t);
                }
            }
            for(int j=1;j<sides-1;j++){
                idx.Add(0);idx.Add(j+1);idx.Add(j);
                int a=v.Count-sides;idx.Add(a);idx.Add(a+j);idx.Add(a+j+1);
            }
            var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(idx,0);mesh.RecalculateNormals();
            return mesh;
        }
        void Venue()
        {
            var mat=transform.Find("Mat").GetComponent<Renderer>().sharedMaterial;
            var grain=new Texture2D(512,1024,TextureFormat.RGBA32,true);
            var rng=new System.Random(313);
            Color32[] pixels=new Color32[512*1024];
            for(int i=0;i<pixels.Length;i++){
                float x=(i%512)/511f-.5f,z=(i/512)/1023f-.5f;
                float wash=.86f-.81f*x*x+.09f*Mathf.Cos(z*16)+.03f*Mathf.Cos(x*33);
                float streak=Mathf.Exp(-Mathf.Pow((Mathf.Abs(x)-.345f)*10,2))*Mathf.Pow(Mathf.Max(0,Mathf.Cos(z*35)),4);
                wash+=streak*.16f;
                float graininess=(float)rng.NextDouble()*.059f;
                pixels[i]=new Color(.05f,.415f,.32f)*(wash-graininess);
            }
            grain.SetPixels32(pixels);grain.Apply(true,true);grain.anisoLevel=8;
            mat.color=Color.white;mat.mainTexture=grain;mat.SetFloat("_Smoothness",.32f);
            var dark=Surface(0x0A1920);var blue=Ink(0x527975);var ice=Ink(0xACE6EB);
            var lime=Ink(0xBAF74D);
            // Group distant geometry by material so individual seats do not generate draw calls.
            var seating=new Dictionary<Material,List<CombineInstance>>();
            var seat=Sections("Seat",new[]{new Vector3(-.5f,.4f,.38f),new Vector3(.2f,.5f,.46f),new Vector3(.39f,.44f,.41f),new Vector3(.5f,.16f,.16f)},8);
            var head=Sections("Spectator",new[]{new Vector3(-.48f,.24f,.25f),new Vector3(0,.5f,.5f),new Vector3(.4f,.38f,.4f),new Vector3(.5f,.15f,.15f)},7);
            void Add(Material m,Mesh mesh,Vector3 p,Vector3 scale){
                if(!seating.ContainsKey(m))seating[m]=new List<CombineInstance>();
                seating[m].Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.TRS(p,Quaternion.identity,scale)});
            }
            Material[] kit={Ink(0x172935),Ink(0x135052),Ink(0x3C5261),Ink(0x304855),Ink(0x694337),Ink(0x58655C),Ink(0x646F74)};
            Material[] skin={Ink(0x89695C),Ink(0x634941),Ink(0xAA8972),Ink(0x9F7360)};
            var hair=Ink(0x0D1017);
            foreach(var m in kit)m.color*=.36f;
            foreach(var m in skin)m.color*=.4f;
            void Crowd(Vector3 p){
                if(rng.NextDouble()>.74)return;
                float offset=(float)rng.NextDouble()*.084f;
                p.x+=((float)rng.NextDouble()-.5f)*.106f;
                p.y+=((float)rng.NextDouble()-.5f)*.16f;
                Add(kit[rng.Next(kit.Length)],seat,p+new Vector3(0,.18f,0),new Vector3(.44f,.5f,.34f));
                Add(skin[rng.Next(skin.Length)],head,p+new Vector3(0,.49f+offset,0),new Vector3(.21f,.245f,.21f));
                Add(hair,head,p+new Vector3(0,.563f+offset,0),new Vector3(.23f,.14f,.231f));
            }
            for(int row=0;row<8;row++){
                float y=2.8f+row*.35f;
                for(int i=-19;i<=19;i++){
                    if(Mathf.Abs(i)%9==0)continue;
                    float x=i*.55f;
                    Crowd(new Vector3(x,y,10.06f+row*.22f));
                }
                Box("Terrace",dark,0,y-.165f,10.23f+row*.22f,22,.32f,.4f);
            }
            foreach(int sign in new[]{-1,1}){
                for(int j=0;j<6;j++)for(int i=-16;i<=16;i++){
                    if(i%8!=0)Crowd(new Vector3(sign*(5.9f+j*.72f),.55f+j*.24f,i*.54f));
                }
                Box("Side fascia",dark,sign*5.13f,.38f,0,.08f,.8f,20);
                Box("Edge light",blue,sign*5.06f,.751f,0,.02f,.025f,20);
                for(int n=-4;n<=4;n++){
                    Box("Bay",dark,sign*10.1f,4.92f,n*2.4f,.21f,2.32f,2.17f);
                    Box("Bay light",blue,sign*9.98f,3.84f,n*2.4f,.01f,.048f,2.13f);
                    Box("Top rail",ice,sign*9.97f,6.16f,n*2.4f,.01f,.02f,2.13f);
                }
                for(int j=0;j<6;j++){
                    Box("Aisle",blue,sign*(5.7f+j*.72f),.28f+j*.24f,0,.038f,.025f,.81f);
                }
                for(int i=-3;i<=3;i++)for(int j=0;j<3;j++){
                    Box("Stripe",lime,sign*5.078f,.385f,i*2.6f+j*.15f,.017f,.35f,.073f).transform.localRotation=Quaternion.Euler(20,0,0);
                }
                for(int i=0;i<4;i++)Box("Flood",ice,sign*(5.8f+.49f*i),7.1f,9.3f,.38f,.112f,.16f);
                Box("Safety pad",dark,sign*3.05f,.31f,0,.146f,.61f,.15f);
                Box("Safety stripe",lime,sign*3.05f,.56f,0,.15f,.046f,.155f);
            }
            foreach(var group in seating){
                var mesh=new Mesh{indexFormat=IndexFormat.UInt32};
                mesh.CombineMeshes(group.Value.ToArray());
                var t=Joint(transform,"Spectator section");
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=group.Key;r.shadowCastingMode=ShadowCastingMode.Off;
            }
            foreach(Transform t in transform)if(t.name=="Terrace"||t.name=="Flood"||t.name=="Side fascia")t.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            Box("Balcony",dark,0,6.17f,10.55f,22,.46f,.58f);
            for(int i=-9;i<=9;i++){
                Box("Balcony light",i%4==0?lime:blue,i*1.16f,6.04f,10.18f,1.125f,.053f,.03f);
                Box("Rib",dark,i*1.16f,8.38f,11.3f,.084f,4.1f,.09f);
            }
            // Place the far-side gallery behind the lower LED board.
            foreach(Transform t in transform)if(t.name=="Arena"){
                t.localPosition=new Vector3(0,1.3f,11);t.localScale=new Vector3(26,2.6f,1);
            }
            RenderSettings.ambientLight=new Color(.48f,.54f,.56f);
            var flood=GameObject.Find("Court flood").GetComponent<Light>();
            flood.intensity=1.05f;flood.shadowStrength=.63f;flood.shadowBias=.032f;flood.shadowNormalBias=.18f;
            flood.transform.rotation=Quaternion.Euler(68,26,0);
        }
    }
}
