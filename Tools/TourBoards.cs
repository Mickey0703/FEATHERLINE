// Run with .NET Framework csc /r:System.Drawing.dll from the repository root.
// Original tour artwork. Each atlas holds the end board, side board, ribbon, pennant and floor mark.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;

class TourBoards {
    static string[] city={"KUALA LUMPUR","SINGAPORE","TOKYO","COPENHAGEN","PARIS","SHANGHAI"};
    static string[] title={"OPEN","MASTERS","OPEN","MASTERS","WORLD CHAMPIONSHIPS","TOUR FINALS"};
    static string[] code={"KUL","SIN","TYO","CPH","PAR","SHA"};
    static string[] baseInk={"063734","082651","360F29","122F43","25184A","241337"};
    static string[] bright={"E5FF67","55EDF2","FF667A","F99253","C4ABFF","FFD073"};
    static PrivateFontCollection fonts=new PrivateFontCollection();
    static Graphics g;
    static int stop;
    static Color ink,accent;
    static Color Rgb(string s){return ColorTranslator.FromHtml("#"+s);}
    static void Text(string s,float x,float y,float w,float h,Color color){
        using(var path=new GraphicsPath())
        using(var brush=new SolidBrush(color)){
            path.AddString(s,fonts.Families[0],(int)FontStyle.Bold,180,new PointF(0,0),StringFormat.GenericTypographic);
            var b=path.GetBounds();float k=Math.Min(w/b.Width,h/b.Height);
            using(var matrix=new Matrix(k,0,0,k,x+(w-b.Width*k)/2-b.Left*k,y+(h-b.Height*k)/2-b.Top*k))
                path.Transform(matrix);
            g.FillPath(brush,path);
        }
    }
    static void Shape(Brush brush,params float[] pts){
        var arr=new PointF[pts.Length/2];
        for(int i=0;i<arr.Length;i++)arr[i]=new PointF(pts[i*2],pts[2*i+1]);
        g.FillPolygon(brush,arr);
    }
    static void Crest(float x,float y,float width,Color color){
        var state=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(width/200,width/200);
        using(var b=new SolidBrush(color))
        using(var pen=new Pen(color,10)){
            switch(stop){
            case 0: // Twin spires and stepped setbacks.
                foreach(int d in new[]{-1,1}){
                    var saved=g.Save();g.ScaleTransform(d,1);
                    Shape(b,12,82,12,-28,24,-28,24,-45,35,-45,45,-99,55,-45,66,-45,66,-28,78,-28,78,82,56,82,56,-9,36,-9,36,82);
                    g.Restore(saved);
                }
                g.FillRectangle(b,-35,15,70,13);break;
            case 1: // Three towers beneath the curved sky terrace.
                for(int i=-1;i<=1;i++)Shape(b,i*55-17,-27,i*55+15,-32,i*55+21,55,i*55-18,55);
                Shape(b,-96,-51,98,-82,76,-49,-75,-31);
                pen.Width=9;
                for(int k=0;k<2;k++)g.DrawBezier(pen,-90,70+k*18,-20,49+k*18,14,92+k*18,90,65+k*18);break;
            case 2: // Rising sun with petal cutouts.
                g.FillEllipse(b,-42,-42,84,84);
                for(int i=0;i<6;i++){
                    Shape(b,-21,-55,-18,-83,0,-98,18,-83,21,-55,0,-65);
                    g.RotateTransform(60);
                }break;
            case 3: // Harbour gables.
                for(int i=-1;i<=1;i++){
                    int a=i*58,t=i==0?-86:-52;
                    Shape(b,a-24,49,a-24,t+26,a,t,a+24,t+26,a+24,49,a+8,49,a+8,t+34,a,t+23,a-8,t+34,a-8,49);
                }
                for(int i=0;i<2;i++)g.DrawBezier(pen,-90,70+i*18,-38,43+i*18,26,96+i*18,90,62+i*18);break;
            case 4: // Tower and arch.
                Shape(b,-87,87,-49,34,-20,-41,-9,-94,9,-94,20,-41,49,34,87,87,56,87,24,50,-24,50,-56,87);
                g.FillRectangle(b,-60,17,120,10);
                using(var hole=new SolidBrush(ink))Shape(hole,-21,7,0,-49,21,7);break;
            case 5: // Tower spheres and a fan of golden rays.
                g.FillRectangle(b,-7,-99,14,145);g.FillEllipse(b,-15,-68,30,30);g.FillEllipse(b,-28,-20,56,56);
                Shape(b,-40,85,-9,24,9,24,40,85,24,85,0,46,-24,85);
                foreach(int d in new[]{-1,1}){
                    g.DrawLine(pen,46*d,52,70*d,-50);g.DrawLine(pen,58*d,78,94*d,8);
                }break;
            }
        }
        g.Restore(state);
    }
    static void Panel(int x,int y,int w,int h){
        g.ResetTransform();g.ResetClip();g.SetClip(new Rectangle(x,y,w,h));g.TranslateTransform(x,y);
        using(var bg=new LinearGradientBrush(new Rectangle(0,0,w,h),ink,Color.FromArgb(ink.R+13,ink.G+13,ink.B+25),35f))
            g.FillRectangle(bg,0,0,w,h);
        using(var pen=new Pen(Color.FromArgb(45,accent),5)){
            for(int i=0;i<10;i++){
                float r=i*29;
                if(stop==2 || stop==4)g.DrawEllipse(pen,w-.6f*h-r,-.48f*h-r,h+2*r,h+2*r);
                else if(stop==1 || stop==3)g.DrawBezier(pen,w-416,h+r,w-160,h*.6f+r,w-160,r,w,r-h*.36f);
                else g.DrawLine(pen,w-h*.5f-r,h,w-r*.48f,0);
            }
        }
    }
    static void Main(){
        string dir="Game/Assets/FeatherLine/Resources/";
        fonts.AddFontFile(Path.GetFullPath(dir+"Type/BarlowSemiCondensed-Bold.ttf"));
        Directory.CreateDirectory(dir+"Tour");
        for(stop=0;stop<6;stop++){
            ink=Rgb(baseInk[stop]);accent=Rgb(bright[stop]);
            using(var bitmap=new Bitmap(2048,1024,PixelFormat.Format24bppRgb))
            using(g=Graphics.FromImage(bitmap)){
                g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(ink);
                Panel(0,0,2048,304);
                Crest(164,152,239,accent);
                Text(city[stop]+" "+title[stop],308,65,1585,169,Color.White);
                Panel(0,320,1024,336);
                Crest(148,167,225,accent);
                Text(city[stop],267,50,684,126,Color.White);
                Text(title[stop],264,210,693,72,accent);
                Panel(0,672,1024,204);
                Text(city[stop]+"  /  "+title[stop],41,44,940,115,accent);
                Panel(1040,320,300,688);
                using(var strip=new SolidBrush(accent))g.FillRectangle(strip,0,0,300,18);
                Crest(150,208,224,accent);Text(code[stop],27,407,246,114,Color.White);
                using(var pen=new Pen(accent,8))for(int i=0;i<3;i++)g.DrawLine(pen,60,580+i*20,240,550+i*20);
                Panel(1360,320,672,672);
                using(var mat=new SolidBrush(ink))g.FillRectangle(mat,0,0,672,672);
                Crest(336,336,604,Color.White);
                bitmap.Save(dir+"Tour/Stop"+stop+".png",ImageFormat.Png);
            }
        }
    }
}
