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
            if(name=="Shirt"){
                var detailed=new List<Vector3>();
                for(int i=1;i<sections.Length;i++)
                    for(int j=0;j<7;j++)detailed.Add(Vector3.Lerp(sections[i-1],sections[i],j/7f));
                detailed.Add(sections[sections.Length-1]);sections=detailed.ToArray();
            }
            for(int i=0;i<sections.Length;i++){
                var r=sections[i];
                for(int j=0;j<sides;j++){
                    float a=j*2*Mathf.PI/sides;
                    float fold=name=="Shirt"?1+(.012f+.018f*Mathf.Clamp01(1-3*r.x))*Mathf.Sin(13*a+8*r.x)+.013f*Mathf.Sin(25*a-13*r.x):1;
                    if(name=="Shirt"){
                        float waist=Mathf.Exp(-Mathf.Pow((r.x-.061f)*7.9f,2));
                        fold+=waist*(.029f*Mathf.Sin(72*r.x+3*Mathf.Sin(4*a))+.023f*Mathf.Sin(102*r.x+6*a));
                    }
                    v.Add(new Vector3(r.y*Mathf.Sin(a)*fold,r.x,r.z*Mathf.Cos(a)*fold));
                    uv.Add(new Vector2(1-j/(float)sides,name=="Shirt"?(r.x+.067f)/.557f:i/(float)sections.Length));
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

            var rng=new System.Random(313);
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
            var hair=Ink(0x070911);
            foreach(var m in kit)m.color*=.55f;
            foreach(var m in skin)m.color*=.52f;
            void Crowd(Vector3 p){
                if(rng.NextDouble()>.95)return;
                float offset=(float)rng.NextDouble()*.115f;
                p.x+=((float)rng.NextDouble()-.5f)*.106f;
                p.y+=((float)rng.NextDouble()-.5f)*.19f;
                var cloth=kit[rng.Next(kit.Length)];
                var face=skin[rng.Next(skin.Length)];
                bool side=p.z<9;
                Vector3 right=side?Vector3.forward:Vector3.right;
                Vector3 front=side?-Mathf.Sign(p.x)*Vector3.right:Vector3.back;
                Vector3 Size(float x,float y,float z)=>side?new Vector3(z,y,x):new Vector3(x,y,z);
                foreach(int d in new[]{-1,1}){
                    var elbow=p+d*right*.2f+front*.056f;
                    Add(cloth,head,elbow+Vector3.up*.205f,Size(.135f,.29f,.16f));
                    Add(face,head,elbow+Vector3.up*.10f+front*.127f,Size(.083f,.111f,.29f));
                    Add(hair,seat,p+d*right*.112f+front*.22f,Size(.167f,.162f,.45f));
                }
                Add(face,head,p+Vector3.up*(.51f+offset)+front*.105f,Size(.052f,.066f,.039f));
                Add(hair,seat,p+Vector3.up*(.549f+offset)-front*.067f,Size(.211f,.19f,.153f));
                if(rng.NextDouble()<.023)Add(ice,seat,p+front*.32f+Vector3.up*.344f,Size(.034f,.06f,.025f));
                Add(cloth,seat,p+new Vector3(0,.18f,0),Size(.414f,.5f+offset,.30f));
                Add(face,head,p+new Vector3(0,.49f+offset,0),Size(.186f,.241f,.203f));
                Add(hair,head,p+new Vector3(0,.563f+offset,0),Size(.201f,.135f,.219f));
            }
            for(int row=0;row<8;row++){
                float y=1.32f+row*.51f;
                for(int i=-19;i<=19;i++){
                    if(Mathf.Abs(i)%9==0)continue;
                    float x=i*.55f;
                    Crowd(new Vector3(x,y,9.94f+row*.25f));
                }
                Box("Terrace",dark,0,y-.165f,10.13f+row*.25f,22,.32f,.4f);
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
                var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=group.Key==ice?ice:new Material(Resources.Load<Shader>("Gallery")){color=group.Key.color};r.shadowCastingMode=ShadowCastingMode.Off;
            }
            foreach(Transform t in transform)if(t.name=="Terrace"||t.name=="Flood"||t.name=="Side fascia")t.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            Box("Balcony",dark,0,6.17f,10.55f,22,.46f,.58f);
            for(int i=-9;i<=9;i++){
                Box("Balcony light",i%4==0?lime:blue,i*1.16f,6.04f,10.18f,1.125f,.053f,.03f);
                Box("Rib",dark,i*1.16f,8.38f,11.3f,.084f,4.1f,.09f);
            }
            // Place the far-side gallery behind the lower LED board.
            foreach(Transform t in transform)if(t.name=="Arena"){
                t.localPosition=new Vector3(0,.49f,11);t.localScale=new Vector3(26,.98f,1);
            }
            RenderSettings.ambientLight=new Color(.48f,.54f,.56f);
            var flood=GameObject.Find("Court flood").GetComponent<Light>();
            flood.intensity=1.05f;flood.shadowStrength=.63f;flood.shadowBias=.032f;flood.shadowNormalBias=.18f;
            flood.transform.rotation=Quaternion.Euler(62,146,0);
            DressCourt(flood);
        }
    }
}
