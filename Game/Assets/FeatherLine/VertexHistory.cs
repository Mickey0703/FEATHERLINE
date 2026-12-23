using UnityEngine;

namespace FeatherLine {
    // Preserve the last rendered pose, not the last intermediate IK update.
    // Dynamic renderers have no skinned-mesh previous-position stream.
    sealed class VertexHistory {
        Vector3[] pending;
        Vector4[] previous;
        int lastFrame=-1;
        public void Upload(Mesh mesh,Vector3[] points){
            if(pending==null){
                pending=new Vector3[points.Length];
                previous=new Vector4[points.Length];
            }
            int frame=Time.frameCount;
            if(frame!=lastFrame){
                var source=lastFrame>=0 && frame==lastFrame+1?pending:points;
                for(int i=0;i<source.Length;i++){
                    Vector3 p=source[i];previous[i]=new Vector4(p.x,p.y,p.z,2);
                }
                mesh.SetUVs(3,previous);
                lastFrame=frame;
            }
            System.Array.Copy(points,pending,points.Length);
            mesh.SetVertices(points);
        }
    }
}
