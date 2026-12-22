using UnityEngine;
namespace Featherline {
 public sealed partial class CourtView {
    // Rings are stored in chest space. The lower rings track the shorts, the upper
    // rings are attached to the shoulder girdle. UVs stay in the relaxed garment.
    sealed class Knit {
        const int around=88,rows=52,stride=around+1;
        readonly VertexHistory history=new VertexHistory();
        readonly Mesh mesh;
        readonly Vector3[] points=new Vector3[stride*rows];
        readonly Vector3[] rest=new Vector3[stride*rows];
        readonly float[] lateral=new float[rows],hem=new float[rows];
        readonly Transform chest,pelvis;
        static float Lobe(float x){return Mathf.Exp(-x*x);}
        public Knit(Transform body,Transform hip,Transform shirt){
            chest=body;pelvis=hip;
            mesh=new Mesh{name="Wu / raglan performance jersey"};mesh.MarkDynamic();
            var uv=new Vector2[points.Length];
            var tris=new int[(rows-1)*around*6];
            for(int j=0;j<rows;j++){
                float t=j/(rows-1f);
                float y=Mathf.Lerp(-.086f,.49f,t);
                float waist=Lobe((t-.34f)/.25f);
                float taper=Ease((t-.88f)/.12f);
                float rx=Mathf.Lerp(.203f+.022f*Lobe(t/.16f)-.024f*waist+.033f*Lobe((t-.818f)/.16f),.068f,taper);
                float rz=Mathf.Lerp(.151f+.015f*Lobe(t/.17f)-.022f*waist+.013f*Lobe((t-.706f)/.167f),.066f,taper);
                lateral[j]=Lobe((t-.79f)/.165f);
                hem[j]=1-Ease((t-.095f)/.62f);
                for(int i=0;i<=around;i++){
                    int k=j*stride+i;
                    float a=i*2*Mathf.PI/around;
                    float sx=Mathf.Sin(a),cz=Mathf.Cos(a);
                    float cut=.039f*Mathf.Max(0,cz)*taper;
                    rest[k]=new Vector3(rx*sx,y-cut,rz*cz);
                    uv[k]=new Vector2(1-i/(float)around,t);
                    if(i==around||j==0)continue;
                    int q=((j-1)*around+i)*6;
                    tris[q]=k-stride;tris[q+1]=k-stride+1;tris[q+2]=k;
                    tris[q+3]=k;tris[q+4]=k-stride+1;tris[q+5]=k+1;
                }
            }
            mesh.vertices=rest;mesh.uv=uv;mesh.triangles=tris;
            shirt.GetComponent<MeshFilter>().sharedMesh=mesh;
        }
        public void Fit(Vector3 left,Vector3 right,float step,float speed){
            var inv=Quaternion.Inverse(chest.localRotation);
            var twist=inv*pelvis.localRotation;
            Vector3 anchor=inv*(pelvis.localPosition+Vector3.up*.093f-chest.localPosition);
            left=inv*(left-chest.localPosition);right=inv*(right-chest.localPosition);
            float shear=Vector3.Dot(twist*Vector3.forward,Vector3.right);
            float motion=Mathf.Sin(step)*speed;
            for(int j=0;j<rows;j++){
                float t=j/(rows-1f),h=hem[j];
                var rot=Quaternion.Slerp(Quaternion.identity,twist,h);
                for(int i=0;i<=around;i++){
                    int k=j*stride+i;
                    var r=rest[k];
                    float side=Mathf.Clamp(r.x*4.55f,-1,1);
                    var arm=side<0?left:right;
                    float lift=Ease((arm.y-.08f)/.56f);
                    float pull=lateral[j]*lift*side*side;
                    float bias=side*(shear*.53f+lift*.55f)+motion*.061f;
                    float fold=Lobe((t-.208f+.057f*bias)/.192f);
                    float a=i*(2*Mathf.PI/around);
                    float wrinkle=fold*(.0051f*Mathf.Sin(t*42+6*bias+2*Mathf.Cos(3*a))+
                        .0027f*Mathf.Sin(t*81+3*bias+Mathf.Sin(6*a)+motion));
                    wrinkle+=.0026f*Mathf.Sin(a*13+4*t+2*bias)*(.72f+.27f*Mathf.Sin(5*a))*(1-t);
                    wrinkle+=.0033f*pull*Mathf.Sin(48*t+8*a);
                    Vector3 p=rot*r+anchor*h;
                    p.y+=pull*.053f+h*(.008f*Mathf.Sin(a*4+motion)+.014f*lift*side*side);
                    p.z+=pull*arm.z*.095f-.006f*h*speed;
                    // Keep the cloth outside the waistband, including during torso twist.
                    var waist=Quaternion.Inverse(twist)*(p-anchor);
                    float radial=Mathf.Sqrt(waist.x*waist.x/.0475f+waist.z*waist.z/.025f);
                    if(t<.22f && radial<1){
                        var push=new Vector3(waist.x,0,waist.z)*(1/Mathf.Max(radial,.1f)-1);
                        p+=twist*push*(1-Ease((t-.105f)/.115f));
                    }
                    p+=rot*new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*wrinkle;
                    points[k]=p;
                }
            }
            history.Upload(mesh,points);mesh.RecalculateNormals();
        }
    }
 }
}
