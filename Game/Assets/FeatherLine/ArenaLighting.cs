using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

namespace FeatherLine {
    public sealed partial class CourtView {
        // The six banks correspond to the light positions used by the kit and court shaders.
        void ArenaLighting(){
            var truss=Surface(0x344054,.54f);
            var bezel=Surface(0x111B29,.34f);
            var cold=Ink(0xFFFFFF);cold.color=new Color(2.25f,2.55f,2.95f);
            var aisle=aisleLight=Ink(0x578BEC);
            var strip=Ink(0xA7D5FF);
            var haze=new Material(Resources.Load<Shader>("LampGlow"));
            var groups=new Dictionary<Material,List<CombineInstance>>();
            var cube=transform.Find("Mat").GetComponent<MeshFilter>().sharedMesh;
            void Plate(Material m,Vector3 center,Vector3 scale,Quaternion q){
                if(!groups.TryGetValue(m,out var list))groups[m]=list=new List<CombineInstance>();
                list.Add(new CombineInstance{mesh=cube,transform=Matrix4x4.TRS(center,q,scale)});
            }
            void Rail(Material m,Vector3 a,Vector3 b,float size){
                Plate(m,(a+b)*.5f,new Vector3(size,size,(b-a).magnitude),Quaternion.LookRotation(b-a));
            }
            foreach(Transform child in transform){
                if(child.name=="LED bank"||child.name=="Light housing"||child.name=="Ceiling lights")
                    child.gameObject.SetActive(false);
            }
            foreach(int side in new[]{-1,1}){
                float x=4.15f*side;
                for(int j=-1;j<=1;j++){
                    var p=new Vector3(x,7.45f,5.45f*j);
                    var q=Quaternion.LookRotation(new Vector3(-x,-6.4f,-j*2.4f),Vector3.forward);
                    Plate(bezel,p,new Vector3(.74f,2.12f,.18f),q);
                    for(int k=-4;k<=4;k++){
                        for(int r=-1;r<=1;r++){
                            var offset=new Vector3(r*.218f,k*.222f,.101f);
                            Plate(cold,p+q*offset,new Vector3(.165f,.168f,.021f),q);
                        }
                    }
                    Rail(truss,p,p+Vector3.up*3.91f,.044f);
                }
                for(int tier=0;tier<2;tier++){
                    float y=7.94f+tier*.35f;
                    Rail(truss,new Vector3(x,y,-9),new Vector3(x,y,10),.075f);
                    for(int i=-9;i<10;i++){
                        Rail(truss,new Vector3(x,y,i),new Vector3(x,8.29f-tier*.35f,i+1),.038f);
                    }
                }
                var glow=Part(transform,"Light scatter",haze,side*4.35f,6.71f,9.39f,4.9f,1.95f,1,PrimitiveType.Quad);
                glow.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
                // A second row faces the stands above the far baseline.
                for(int row=0;row<3;row++)for(int j=0;j<12;j++){
                    var p=new Vector3((3.34f+j*.184f)*side,6.56f+.151f*row,9.55f);
                    Plate(bezel,p,new Vector3(.18f,.15f,.24f),Quaternion.identity);
                    Plate(cold,p+Vector3.back*.127f,new Vector3(.124f,.098f,.022f),Quaternion.identity);
                }
                Rail(aisle,new Vector3(side*5.03f,.85f,-9.9f),new Vector3(side*5.03f,.85f,9.9f),.019f);
                Rail(truss,new Vector3(side*5.42f,.92f,-9.9f),new Vector3(side*5.42f,.92f,9.9f),.045f);
                for(int j=-5;j<=5;j++){
                    var p=new Vector3(side*5.42f,.92f,j*1.95f);
                    Rail(truss,p,p+Vector3.down,.043f);
                    Rail(strip,p+Vector3.back*.12f,p+Vector3.forward*.12f,.018f);
                }
                for(int row=0;row<8;row++){
                    Vector3 a=new Vector3(5.34f*side,1.76f+row*.51f,9.67f+row*.25f);
                    Rail(truss,a,a-Vector3.up*.76f,.031f);
                    if(row<7)Rail(truss,a,a+new Vector3(0,.51f,.25f),.031f);
                }
            }
            // Upper gantries, suspended cross members and exit strips, batched with the banks.
            for(int i=-2;i<=2;i++){
                float z=i*4.4f;
                foreach(float y in new[]{8.4f,8.82f})Rail(truss,new Vector3(-10,y,z),new Vector3(10,y,z),.06f);
                for(int j=-10;j<10;j++){
                    float offset=j%2==0?.42f:0;
                    Rail(truss,new Vector3(j,8.4f+offset,z),new Vector3(j+1,8.82f-offset,z),.035f);
                }
            }
            for(int i=-3;i<=3;i++){
                var p=new Vector3(i*2.66f,7.29f,10.6f);
                Plate(bezel,p,new Vector3(2.55f,1.52f,.42f),Quaternion.identity);
                Rail(aisle,p+new Vector3(-1.22f,.56f,-.25f),p+new Vector3(1.22f,.56f,-.25f),.028f);
                for(int n=-4;n<=4;n++){
                    var a=p+new Vector3(n*.264f,-.10f,-.219f);
                    Plate(truss,a,new Vector3(.034f,.95f,.048f),Quaternion.identity);
                }
            }
            foreach(var pair in groups){
                var mesh=new Mesh{name="Batched arena fixtures"};
                mesh.CombineMeshes(pair.Value.ToArray());
                var node=Joint(transform,"Arena fixtures").gameObject;
                node.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=node.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=pair.Key;renderer.shadowCastingMode=ShadowCastingMode.Off;
            }
        }
    }
}
