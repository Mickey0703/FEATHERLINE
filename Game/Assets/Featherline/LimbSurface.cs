using UnityEngine;
namespace Featherline {
    public sealed partial class CourtView {
        // One deforming surface passes through the two bones. All rings share vertices
        // at the joint, so normal interpolation remains continuous as the joint flexes.
        sealed class LimbSurface {
            const int sides=24;
            static readonly float[] stations={-.73f,-.56f,-.44f,-.32f,-.22f,-.14f,-.08f,-.036f,0,.036f,.08f,.15f,.23f,.33f,.45f,.58f,.73f,.88f,.99f};
            static readonly float[] arm={48,56,59,56,50,45,43,42,42,41,42,46,48,46,42,37,32,29,28};
            static readonly float[] leg={81,88,86,80,73,65,61,59,59,58,56,55,59,62,59,53,46,39,36};
            readonly float[] width;
            readonly VertexHistory history=new VertexHistory();
            readonly Mesh mesh;
            readonly Vector3[] vertices=new Vector3[stations.Length*sides];
            readonly Vector2[] circle=new Vector2[sides];
            public LimbSurface(Transform parent,Material skin,bool upper){
                width=upper?arm:leg;
                var go=Joint(parent,upper?"Arm":"Leg").gameObject;
                mesh=new Mesh{name=go.name};mesh.MarkDynamic();
                var uv=new Vector2[vertices.Length];
                var indices=new int[(stations.Length-1)*sides*6];
                for(int k=0;k<sides;k++){
                    float angle=k*(Mathf.PI*2/sides);
                    circle[k]=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));
                    for(int j=0;j<stations.Length;j++){
                        int a=j*sides+k,b=j*sides+(k+1)%sides;
                        uv[a]=new Vector2(k/(float)sides,.5f+stations[j]*.5f);
                        if(j==0)continue;
                        int f=(a-sides)*6;
                        indices[f]=a-sides;indices[f+1]=b-sides;indices[f+2]=a;
                        indices[f+3]=a;indices[f+4]=b-sides;indices[f+5]=b;
                    }
                }
                mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=indices;
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=skin;
                // This mesh is born with zero vertices in world space. Its bounds must also
                // cover the close service camera and poses outside the previous frame.
                renderer.localBounds=new Bounds(Vector3.up*1.15f,new Vector3(3.6f,3.4f,3.6f));
            }
            public void Fit(Vector3 start,Vector3 joint,Vector3 end){
                var incoming=(joint-start).normalized;
                var outgoing=(end-joint).normalized;
                var a=Quaternion.FromToRotation(Vector3.up,incoming);
                var b=Quaternion.FromToRotation(incoming,outgoing)*a;
                for(int j=0;j<stations.Length;j++){
                    float t=stations[j];
                    var center=joint+(t<0?joint-start:end-joint)*t;
                    var rot=Quaternion.Slerp(a,b,Ease((t+.19f)/.38f));
                    var right=rot*Vector3.right*(width[j]*.001f);
                    var front=rot*Vector3.forward*(width[j]*.00105f);
                    for(int k=0;k<sides;k++)
                        vertices[j*sides+k]=center+right*circle[k].x+front*circle[k].y;
                }
                history.Upload(mesh,vertices);mesh.RecalculateBounds();mesh.RecalculateNormals();
            }
        }
    }
}
