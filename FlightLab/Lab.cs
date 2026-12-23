using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using FeatherLine;

sealed class Lab : Form
{
    Shot shot;
    Flight flight;
    double x=-1.45,z=5.7,power=1;
    bool played,slow;
    readonly Stopwatch watch=new Stopwatch();
    readonly Timer timer=new Timer();
    static readonly Color lime=Hex("C4FA50"), white=Hex("F2F8F3"), muted=Hex("A4B9AF"), amber=Hex("FFAF74");
    static Color Hex(string h){return ColorTranslator.FromHtml("#"+h);}
    static double Limit(double v,double lo,double hi){return Math.Max(lo,Math.Min(hi,v));}
    static double[] targets={5.7,1.65,4.9};
    static string[] names={"高远球","吊球","杀球"};
    static string[] en={"CLEAR","DROP","SMASH"};

    public Lab()
    {
        Text="FeatherLine    /    飞行测试场    0.1";
        DoubleBuffered=true; BackColor=Hex("091410"); KeyPreview=true;
        StartPosition=FormStartPosition.CenterScreen;
        int w=Math.Min(1440,Math.Min(Screen.PrimaryScreen.WorkingArea.Width-80,(Screen.PrimaryScreen.WorkingArea.Height-100)*8/5));
        ClientSize=new Size(w,w*5/8); MinimumSize=new Size(800,530);
        ResizeRedraw=true;
        timer.Interval=15;
        timer.Tick+=delegate { if(Elapsed>=flight.Last.Time){timer.Stop();watch.Stop();} Invalidate(); };
        ResetAim();
    }
    double Elapsed {get{return watch.Elapsed.TotalSeconds*(slow?.32:1);}}
    void ResetAim(){
        timer.Stop();watch.Reset();played=false;
        flight=Flight.Aim(shot,x,z,power);Invalidate();
    }
    void Choose(int i){shot=(Shot)i; z=targets[i]; x=i==1?1.25:-1.45;power=1;ResetAim();}
    void Fire(){played=true;watch.Restart();timer.Start();Invalidate();}
    void Power(int sign){power=Math.Round(Math.Max(.70,Math.Min(1.30,power+Math.Sign(sign)*.05)),2);ResetAim();}
    protected override void OnKeyDown(KeyEventArgs e){
        switch(e.KeyCode){
            case Keys.D1:case Keys.D2:case Keys.D3: Choose(e.KeyValue-49);break;
            case Keys.Space: Fire();break;
            case Keys.R:slow=false;Choose(0);break;
            case Keys.Up:Power(1);break;
            case Keys.Down:Power(-1);break;
            case Keys.S:slow=!slow;Fire();break;
            case Keys.Escape:Close();break;
        }
    }
    protected override void OnMouseWheel(MouseEventArgs e){Power(e.Delta);}
    float ScaleFactor {get{return Math.Min(ClientSize.Width/1440f,ClientSize.Height/900f);}}
    PointF Map(Point p){float s=ScaleFactor;return new PointF((p.X-ClientSize.Width*.5f)/s+720,(p.Y-ClientSize.Height*.5f)/s+450);}
    static PointF P(double a,double b,double h){
        double k=1+.029*b;
        return new PointF((float)(516+101*a/k),(float)((452-32*b-34*h)/k));
    }
    static bool Target(PointF p,out double a,out double b){
        b=(452-p.Y)/(32+.029*p.Y);a=(p.X-516)*(1+.029*b)/101;
        return p.Y>100 && b>=.12 && b<=8.4 && Math.Abs(a)<3.7;
    }
    protected override void OnMouseMove(MouseEventArgs e){
        double a,b;PointF p=Map(e.Location);
        Cursor=Target(p,out a,out b)?Cursors.Cross:(p.X>1064 && p.X<1400 && ((p.Y>=160&&p.Y<=368)||(p.Y>745&&p.Y<856))?Cursors.Hand:Cursors.Default);
    }
    protected override void OnMouseDown(MouseEventArgs e){
        if(e.Button!=MouseButtons.Left)return;
        PointF p=Map(e.Location); double a,b;
        if(Target(p,out a,out b)){x=a;z=b;ResetAim();Fire();}
        else if(p.X>=1064 && p.X<=1400){
            if(p.Y>=160 && p.Y<370) Choose((int)((p.Y-160)/70));
            else if(p.Y>440 && p.Y<490){power=Math.Round(Limit(.70+.60*(p.X-1068)/324,.7,1.3),2);ResetAim();}
            else if(p.Y>=750 && p.Y<814)Fire();
            else if(p.Y>=818 && p.Y<862){slow=!slow;Fire();}
        }
    }
    static void Label(Graphics g,string t,float x,float y,float size,Color c,bool bold=false,bool latin=false,bool right=false){
        using(Font f=new Font(latin?"Segoe UI":"Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(Brush b=new SolidBrush(c))
        using(StringFormat sf=new StringFormat(StringFormat.GenericTypographic)){
            if(right)sf.Alignment=StringAlignment.Far;
            g.DrawString(t,f,b,new PointF(x,y),sf);
        }
    }
    static void Line(Graphics g,Color c,float w,PointF a,PointF b){using(Pen pen=new Pen(c,w))g.DrawLine(pen,a,b);}
    static void Bar(Graphics g,Color c,float x,float y,float w,float h){using(Brush b=new SolidBrush(c))g.FillRectangle(b,x,y,w,h);}
    static void Dot(Graphics g,Color c,PointF p,float w,float h){
        using(Brush b=new SolidBrush(c))g.FillEllipse(b,p.X-w,p.Y-h,w*2,h*2);
    }
    static void Ring(Graphics g,Color c,PointF p,float r){
        using(Pen pen=new Pen(c,2))g.DrawEllipse(pen,p.X-r,p.Y-r*.54f,2*r,1.08f*r);
    }
    static void Polygon(Graphics g,Color c,params PointF[] p){using(Brush b=new SolidBrush(c))g.FillPolygon(b,p);}
    static void Court(Graphics g){
        using(LinearGradientBrush b=new LinearGradientBrush(new Rectangle(0,0,1030,900),Hex("081813"),Hex("14392F"),90f))
            g.FillRectangle(b,0,0,1030,900);
        for(int i=-12;i<13;i++)Line(g,Color.FromArgb(11,white),1,P(i,-9,0),P(i,10,0));
        for(int i=-8;i<=10;i++)Line(g,Color.FromArgb(11,white),1,P(-10,i,0),P(10,i,0));
        using(LinearGradientBrush b=new LinearGradientBrush(new Rectangle(0,140,1030,730),Hex("248366"),Hex("07503F"),85f))
            g.FillPolygon(b,new[]{P(-3.25,-7,0),P(-3.25,7,0),P(3.25,7,0),P(3.25,-7,0)});
        for(int i=-13;i<14;i+=2)Polygon(g,Color.FromArgb(6,white),P(-3.24,i*.5,0),P(3.24,i*.5,0),P(3.24,i*.5+.5,0),P(-3.24,i*.5+.5,0));
        Color paint=Hex("CAE6D9");
        foreach(double d in new[]{-1d,1d}){
            foreach(double a in new[]{2.59,3.05}) Line(g,paint,2.5f,P(d*a,-6.7,0),P(d*a,6.7,0));
            foreach(double b in new[]{1.98,5.94,6.7}) Line(g,paint,2.5f,P(-3.05,d*b,0),P(3.05,d*b,0));
            Line(g,paint,2.5f,P(0,d*1.98,0),P(0,d*6.7,0));
            Line(g,white,4,P(0,d*6.7,0),P(0,d*6.6,0));
            Line(g,Hex("EBCF69"),5,P(d*3.05,0,0),P(d*3.05,0,1.55));
            Dot(g,Hex("D6B14A"),P(d*3.05,0,0),8,4);
        }
        Polygon(g,Color.FromArgb(92,0,15,8),P(-3.04,0,1.55),P(3.04,0,1.55),P(3.04,0,.77),P(-3.04,0,.77));
        for(int i=-75;i<=75;i++)Line(g,Color.FromArgb(130,8,23,18),1,P(i*.04,0,.77),P(i*.04,0,1.53));
        for(int i=0;i<7;i++)Line(g,Color.FromArgb(110,8,23,18),1,P(-3.04,0,.77+i*.11),P(3.04,0,.77+i*.11));
        Line(g,white,3,P(-3.05,0,1.55),P(0,0,1.524));Line(g,white,3,P(0,0,1.524),P(3.05,0,1.55));
    }
    static void Shuttle(Graphics g,Sample s){
        PointF p=P(s.P.X,s.P.Z,s.P.Y),q=P(s.P.X+s.V.X*.01,s.P.Z+s.V.Z*.01,s.P.Y+s.V.Y*.01);
        Dot(g,Color.FromArgb(100,0,14,8),P(s.P.X,s.P.Z,0),11,4);
        GraphicsState save=g.Save();g.TranslateTransform(p.X,p.Y);g.RotateTransform((float)(Math.Atan2(q.Y-p.Y,q.X-p.X)*180/Math.PI));
        Polygon(g,white,new PointF(-4,-4),new PointF(-26,-10),new PointF(-26,10),new PointF(-4,4));
        for(int i=-2;i<=2;i++)Line(g,Hex("89AAA2"),.85f,new PointF(-6,i*1.5f),new PointF(-25,i*4));
        Bar(g,lime,-9,-5,4,10);Dot(g,white,new PointF(0,0),6,5);
        g.Restore(save);
    }
    void Render(Graphics g,double t){
        g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        g.Clear(Hex("091410"));g.TranslateTransform((ClientSize.Width-1440*ScaleFactor)/2,(ClientSize.Height-900*ScaleFactor)/2);
        g.ScaleTransform(ScaleFactor,ScaleFactor);g.SetClip(new Rectangle(0,0,1440,900));
        Court(g);
        Sample now=flight.At(t);
        bool done=played && t>=flight.Last.Time;
        PointF target=P(x,z,0);Color result=flight.Result==Verdict.In?lime:amber;
        Dot(g,Color.FromArgb(38,lime),target,33,18);Ring(g,lime,target,30);Ring(g,lime,target,11);
        PointF prev=P(0,-4.65,2.82);
        for(int i=1;i<flight.Path.Count;i++){
            Sample s=flight.Path[i];PointF pt=P(s.P.X,s.P.Z,s.P.Y);
            if(s.Time<=t) Line(g,lime,3,prev,pt);
            else if(i%6==0)Dot(g,Color.FromArgb(190,white),pt,2,2);
            prev=pt;
        }
        if(done){PointF end=P(now.P.X,now.P.Z,now.P.Y);Ring(g,result,end,20);Dot(g,result,end,6,5);}
        else Shuttle(g,now);
        for(int i=0;i<3;i++) {
            float a=44+12*i;
            Polygon(g,lime,new PointF(a,66),new PointF(a+13,36),new PointF(a+22,36),new PointF(a+9,66));
        }
        Label(g,"FeatherLine",100,29,30,white,true,true);
        Label(g,"FLIGHT LAB     /     0.1",980,39,16,muted,true,true,true);
        Label(g,"单击对面场地瞄准并击球",44,102,19,white,true);
        Label(g,"滚轮调力度      R  重置",44,135,16,muted);
        Bar(g,Hex("0A1712"),1030,0,410,900);
        Label(g,"飞行测试场",1068,34,32,white,true);
        Label(g,"固定后场击球点    /    单打边线",1068,91,17,muted);
        for(int i=0;i<3;i++){
            bool a=(int)shot==i;float y=160+70*i;
            Color c=a?lime:white;
            Bar(g,a?Hex("213726"):Hex("14251E"),1068,y,324,60);
            if(a)Bar(g,lime,1068,y,4,60);
            Label(g,(i+1).ToString(),1087,y+16,19,c,true,true);
            Label(g,names[i],1125,y+14,21,c,true);
            Label(g,en[i],1372,y+20,15,c,true,true,true);
        }
        Label(g,"发力",1068,401,18,muted);
        Label(g,power.ToString("0%"),1392,392,28,white,true,true,true);
        Bar(g,Hex("345044"),1068,460,324,4);
        float dx=(float)((power-.7)*540);
        Bar(g,lime,1068,460,dx,4);Dot(g,lime,new PointF(1068+dx,462),7,7);
        string title=done?(flight.Result==Verdict.In?"界内":flight.Result==Verdict.Net?"下网":"界外"):(played?"飞行中":"准备击球");
        Label(g,title,1068,501,25,done?result:lime,true);
        string[] fields={"出球速度","最高点","过网余量","飞行时间"};
        string[] vals={(flight.Path[0].V.Norm*3.6).ToString("0")+" km/h",flight.Peak.ToString("0.00")+" m",
            double.IsNaN(flight.Clearance)?"—":flight.Clearance.ToString("+0.00;-0.00;0.00")+" m",flight.Last.Time.ToString("0.00")+" s"};
        for(int i=0;i<4;i++){
            float y=558+i*42; Label(g,fields[i],1068,y,18,muted);Label(g,vals[i],1392,y-3,21,white,true,true,true);
        }
        Bar(g,lime,1068,750,324,62);Label(g,played?"重打这一拍":"击球",1090,767,20,Hex("091410"),true);
        Label(g,"SPACE",1372,771,15,Hex("091410"),true,true,true);
        Label(g,slow?"S    恢复原速":"S    慢动作回放",1068,834,17,muted);
        Label(g,"ESC    退出",1392,834,17,muted,false,false,true);
    }
    protected override void OnPaint(PaintEventArgs e){Render(e.Graphics,Elapsed);}
    [STAThread] static void Main(string[] args){
        Application.EnableVisualStyles();
        using(Lab app=new Lab()){
            if(args.Length==2 && args[0]=="--preview"){
                app.ClientSize=new Size(1440,900);
                using(Bitmap b=new Bitmap(1440,900))
                using(Graphics g=Graphics.FromImage(b)){
                    app.played=true;app.Render(g,app.flight.Last.Time*.49);
                    b.Save(args[1],System.Drawing.Imaging.ImageFormat.Png);
                }
            } else Application.Run(app);
        }
    }
}
