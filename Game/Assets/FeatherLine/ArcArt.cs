using UnityEngine;
using UnityEngine.UI;

namespace FeatherLine
{
    public sealed partial class CourtView
    {
        Texture2D chassis, charge, gleam, halo,wordmarkLines;
        readonly Texture2D[] marks=new Texture2D[23];

        static Texture2D SurfaceMap(int w,int h,Color32[] pixels){
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,true);
            texture.wrapMode=TextureWrapMode.Clamp;
            texture.filterMode=FilterMode.Trilinear;
            texture.SetPixels32(pixels);texture.Apply(true,true);
            return texture;
        }
        // Bake all three strokes into a single filtered mask. No rotated UI edges.
        static Texture2D WordmarkLines(){
            const int scale=4,w=292*scale,h=30*scale;
            var pixels=new Color32[w*h];
            for(int j=0;j<h;j++)for(int i=0;i<w;i++){
                float x=(i+.5f)/scale,y=(j+.5f)/scale;
                float coverage=0;
                for(int k=0;k<3;k++){
                    float start=2+11*k,length=287-64*k;
                    float line=16.5f+5.9f*k-.0454f*x;
                    float edge=Mathf.Min(x-start,start+length-x);
                    float distance=Mathf.Min(edge,(4-k)*.5f-Mathf.Abs(y-line));
                    coverage=Mathf.Max(coverage,Mathf.Clamp01(.5f+distance*2f));
                }
                pixels[(h-1-j)*w+i]=new Color(1,1,1,coverage);
            }
            return SurfaceMap(w,h,pixels);
        }
        // Material masks are generated once. The same edge profile is used at every resolution.
        void MakeArcArt(){
            wordmarkLines=WordmarkLines();
            const int w=864,h=132;
            Color32[] a=new Color32[w*h],b=new Color32[w*h];
            var noise=new System.Random(19);
            for(int j=0;j<h;j++)for(int i=0;i<w;i++){
                int k=j*w+i;
                float u=i/(float)w,v=j/(float)h;
                int edge=Mathf.Min(Mathf.Min(i,w-1-i),Mathf.Min(j,h-1-j));
                float cut=Mathf.Min(w-i+j-32,i+h-j-13);
                if(cut<=0 || (i>647&&i<724&&j<5))continue;
                bool bevel=edge<2||cut<3;
                float grain=((float)noise.NextDouble()-.5f)*.05f;
                float scan=j%5==0?.048f:0;
                float hatch=(i+j)%15<4?.048f:0;
                float r=grain+scan+v*.046f+(u>.79f?hatch:0);
                a[k]=bevel?new Color32(145,167,185,156):
                    (Color32)new Color(.04f+r*.23f,.06f+r*.29f,.10f+r*.32f,.91f-u*.18f);
                float facet=u+v*.057f;
                float light=.87f+v*.10f+grain*.76f-scan*.49f;
                if(facet>.76f)light-=.035f;
                if(facet>.82f)light-=hatch;
                if(facet>.965f)light-=.08f;
                b[k]=bevel?new Color32(255,255,255,255):
                    (Color32)new Color(light+.05f,light,light);
            }
            chassis=SurfaceMap(w,h,a);charge=SurfaceMap(w,h,b);
            var strip=new Color32[256];
            for(int i=0;i<256;i++)strip[i]=new Color(1,1,1,Mathf.Pow(Mathf.Sin(i*Mathf.PI/255),4));
            gleam=SurfaceMap(256,1,strip);
            var glow=new Color32[256*64];
            for(int j=0;j<64;j++)for(int i=0;i<256;i++){
                float e=Mathf.Min(Mathf.Min(i,255-i)/13f,Mathf.Min(j,63-j)/9f);
                glow[j*256+i]=new Color(1,1,1,Mathf.SmoothStep(0,1,e));
            }
            halo=SurfaceMap(256,64,glow);
            for(int i=0;i<marks.Length;i++)marks[i]=MakeMark(i);
        }
        // Signed distance strokes in a 32-unit grid. Keep the line weight of small glyphs consistent.
        static Texture2D MakeMark(int id){
            const int n=128;
            var pixels=new Color32[n*n];
            void Stroke(float x,float y,float X,float Y,float width=2.2f,float opacity=1){
                float d=width*.5f+.3f;
                Vector2 p=new Vector2(x,y),line=new Vector2(X-x,Y-y);
                float len=Mathf.Max(.0001f,line.sqrMagnitude);
                int x0=Mathf.Max(0,(int)((Mathf.Min(x,X)-d)*4)),x1=Mathf.Min(n,Mathf.CeilToInt((Mathf.Max(x,X)+d)*4));
                int y0=Mathf.Max(0,(int)((Mathf.Min(y,Y)-d)*4)),y1=Mathf.Min(n,Mathf.CeilToInt((Mathf.Max(y,Y)+d)*4));
                for(int j=y0;j<y1;j++)for(int i=x0;i<x1;i++){
                    Vector2 q=new Vector2((i+.5f)/4,(j+.5f)/4)-p;
                    float dist=(q-line*Mathf.Clamp01(Vector2.Dot(q,line)/len)).magnitude;
                    int k=(n-1-j)*n+i;
                    byte alpha=(byte)(255*opacity*Mathf.Clamp01((width*.5f-dist)*4+.5f));
                    if(alpha>pixels[k].a)pixels[k]=new Color32(255,255,255,alpha);
                }
            }
            void Path(params int[] xy){
                for(int i=2;i<xy.Length;i+=2)Stroke(xy[i-2],xy[i-1],xy[i],xy[i+1]);
            }
            void Circle(float x,float y,float radius,float width=2.2f){
                for(int i=0;i<32;i++){
                    float a=i*Mathf.PI/16,b=a+Mathf.PI/16;
                    Stroke(x+radius*Mathf.Cos(a),y+radius*Mathf.Sin(a),x+radius*Mathf.Cos(b),y+radius*Mathf.Sin(b),width);
                }
            }
            void Wing(){
                Path(7,18,6,6,15,4,27,5,28,15,15,24,7,18);
                Stroke(11,18,15,5,1.65f);Stroke(14,20,25,6,1.65f);
                Path(6,21,4,24,5,28,9,29,12,26,6,21);
            }
            switch(id){
                case 0: Wing();break;
                case 7: Path(3,12,9,5,23,5,29,12,16,28,3,12,29,12);Path(12,6,9,12,16,27,23,12,20,6);break;
                case 1:
                    Circle(16,16,10);Circle(16,16,4);Path(16,2,16,9);Path(16,23,16,30);Path(2,16,9,16);Path(23,16,30,16);break;
                case 2: Path(5,4,24,4,27,7,27,28,5,28,5,4);Path(11,5,11,28);Path(16,11,22,11);Path(16,16,21,16);break;
                case 3:
                    Circle(16,16,9);Circle(16,16,3.3f);
                    for(int i=0;i<8;i++){float t=i*Mathf.PI/4,x=Mathf.Cos(t),y=Mathf.Sin(t);Stroke(16+9*x,16+9*y,16+12*x,16+12*y,4);}
                    break;
                case 4: Path(15,4,5,4,5,28,15,28);Path(12,16,29,16);Path(22,9,29,16,22,23);break;
                case 5: Path(3,5,29,5,29,23,3,23,3,5);Path(16,24,16,28);Path(11,28,21,28);Path(7,18,7,11,14,11);break;
                case 6: for(int i=0;i<4;i++){int x=i%2==0?4:28,y=i<2?4:28;Path(x+(x==4?8:-8),y,x,y,x,y+(y==4?8:-8));}break;
                case 8: Path(5,26,5,20,9,20,9,26);Path(14,26,14,13,18,13,18,26);Path(23,26,23,5,27,5,27,26);break;
                case 9: Path(4,12,9,12,16,6,16,26,9,20,4,20,4,12);Path(21,11,24,15,24,17,21,21);Path(25,7,29,13,29,19,25,25);break;
                case 10: Path(3,26,29,26);Path(5,15,10,8,15,7,20,12,24,21);Path(18,18,24,22,26,15);break;
                case 11: Circle(16,18,10);Path(13,3,19,3);Path(16,12,16,18,22,15);break;
                case 18: Path(5,4,26,13,17,16,14,26,5,4);Path(17,16,27,26);break;
                case 12: Path(4,28,4,4,28,4,28,28,4,28);Path(4,18,28,18);Path(16,5,16,18);Circle(23,11,2.4f);break;
                case 13: Circle(24,9,4);Path(5,28,18,15);Path(5,20,14,11);Path(13,28,21,20);break;
                case 14: Path(4,25,4,7,28,7,28,25);Path(4,16,28,16);Circle(16,16,6);break;
                case 15: Path(4,24,28,24);Circle(16,12,7);Path(16,8,16,12);Stroke(16,15,16,15,2.5f);break;
                case 16: Path(3,17,9,17,12,9,16,23,20,13,23,17,29,17);break;
                case 17: Path(14,6,4,16,14,26);Path(4,16,27,16);break;
                case 19: Path(4,23,12,15,17,19,27,7);Path(18,7,27,7,27,16);break;
                case 20: Path(9,5,26,16,9,27,9,5);Stroke(13,12,13,20,3);break;
                case 21: Path(26,12,26,5,19,12,26,12);Path(26,12,22,7,16,5,9,7,5,14,6,22,13,27,21,26,26,21);break;
                default:Path(5,5,27,5,27,27,5,27,5,5);Path(9,11,21,11);Path(9,16,18,16);Path(9,21,14,21);break;
            }
            return SurfaceMap(n,n,pixels);
        }
    }
}
