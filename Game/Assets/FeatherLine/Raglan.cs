using UnityEngine;
namespace FeatherLine {
 public sealed partial class CourtView {
    sealed class Raglan {
        const int rings=17,segments=40;
        readonly Transform torso;
        readonly int sign;
        readonly VertexHistory history=new VertexHistory();
        readonly Mesh mesh;
        readonly Vector3[] xyz=new Vector3[rings*(segments+1)];
        readonly Vector2[] unit=new Vector2[segments+1];
        public Raglan(Transform player,Transform chest,int side,Material material){
            torso=chest;sign=side;mesh=new Mesh{name="Raglan sleeve"};mesh.MarkDynamic();
            var uv=new Vector2[xyz.Length];
            int[] triangles=new int[(rings-1)*segments*6];
            for(int i=0;i<=segments;i++){
                float a=2*Mathf.PI*i/segments;
                unit[i]=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                for(int j=0;j<rings;j++){
                    int k=j*(segments+1)+i;
                    uv[k]=new Vector2(i/(float)segments,j/(rings-1f));
                    if(j==0 || i==segments)continue;
                    int s=(segments*(j-1)+i)*6;
                    int prev=k-segments-1;
                    triangles[s]=prev;triangles[s+1]=k;triangles[s+2]=prev+1;
                    triangles[s+3]=k;triangles[s+4]=k+1;triangles[s+5]=prev+1;
                }
            }
            if(side>0)System.Array.Reverse(triangles);
            mesh.vertices=xyz;mesh.uv=uv;mesh.triangles=triangles;
            var go=Joint(player,"Shoulder panel").gameObject;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=material;
            r.localBounds=new Bounds(Vector3.up,Vector3.one*3);
        }
        public void Fit(Vector3 shoulder,Vector3 elbow){
            var dir=(elbow-shoulder).normalized;
            var q=torso.localRotation;
            var seam=torso.localPosition+q*new Vector3(sign*.119f,.375f,0);
            var frame=Quaternion.FromToRotation(q*Vector3.right*sign,dir)*q;
            var front=frame*Vector3.forward;
            var across=frame*Vector3.up;
            for(int j=0;j<rings;j++){
                float u=j/(rings-1f);
                var f=Ease(u/.61f);
                var pivot=Vector3.Lerp(seam,shoulder,Ease(u/.52f))+dir*Ease((u-.24f)/.76f)*(.59f*(elbow-shoulder).magnitude);
                for(int i=0;i<=segments;i++){
                    var c=unit[i];
                    var edge=q*new Vector3(0,.088f*c.x,.104f*c.y);
                    var radial=across*c.x+front*c.y;
                    float tension=Vector3.Dot(dir,q*Vector3.up);
                    float wrinkle=.0044f*Mathf.Sin(24*u+6*c.y+3*c.x+2*tension)*Mathf.Sin(Mathf.PI*u);
                    var cap=radial*(.087f-.016f*Ease((u-.54f)/.46f)+wrinkle);
                    xyz[j*(segments+1)+i]=pivot+Vector3.Lerp(edge,cap,f);
                }
            }
            history.Upload(mesh,xyz);mesh.RecalculateNormals();
        }
    }
 }
}
