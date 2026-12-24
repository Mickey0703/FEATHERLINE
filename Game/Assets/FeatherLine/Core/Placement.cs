using System;
namespace FeatherLine
{
    // Coordinates in metres. The far half of the court is always +Z.
    public static class Placement
    {
        public const double Wide=2.22, Front=1.22, Back=6.16;
        public const double Margin=.30, MaxX=Flight.HalfWidth+Margin, MaxZ=Flight.End+Margin;
        // Work in court metres for both mouse modes. Keep the interior 1:1,
        // hold the line through small overshoots, then ease into the outer strip.
        static double Edge(double value,double line)
        {
            const double hold=.24;
            if(value<=line)return value;
            if(value<=line+hold)return line;
            if(value>=line+Margin)return line+Margin;
            double t=(value-line-hold)/(Margin-hold);
            // Keep the initial response 1:1 despite the shorter outer band.
            return line+Margin*t*(.2+.8*t);
        }
        static V3 Anchor(double x,double z)
        {
            return new V3(Math.Sign(x)*Edge(Math.Abs(x),Flight.HalfWidth),0,Edge(z,Flight.End));
        }
        public static bool TryDirect(double x,double z,ref V3 current)
        {
            if(!(Math.Abs(x)<=MaxX && z>0 && z<=MaxZ))return false;
            current=Anchor(x,z);
            return true;
        }
        public static V3 Precision(double u,double v)
        {
            // Preserve the familiar central calibration. The outer bands reach past the lines.
            double side=Math.Min(.5,Math.Abs(u-.5));
            double x=side<=.34?Wide*side/.34:Wide+(MaxX-Wide)*(side-.34)/.16;
            double z=v<=.84?Front+(Back-Front)*Math.Max(0,(v-.16)/.68):
                Back+(MaxZ-Back)*Math.Min(1,(v-.84)/.16);
            return Anchor(u<.5?-x:x,z);
        }
        public static V3 Smart(Shot kind,double direction)
        {
            double x=Math.Max(-1,Math.Min(1,direction))*1.86;
            return new V3(x,0,kind==Shot.Clear?5.88:kind==Shot.Drop?1.78:4.64);
        }
    }
}
