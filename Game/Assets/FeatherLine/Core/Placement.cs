using System;
namespace FeatherLine
{
    // Coordinates in metres. The far half of the court is always +Z.
    public static class Placement
    {
        public const double Wide=2.22, Front=1.22, Back=6.16;
        public const double Margin=.30, MaxX=Flight.HalfWidth+Margin, MaxZ=Flight.End+Margin;
        public static bool TryDirect(double x,double z,ref V3 current)
        {
            if(!(Math.Abs(x)<=MaxX && z>0 && z<=MaxZ))return false;
            current=new V3(x,0,z);
            return true;
        }
        public static V3 Precision(double u,double v)
        {
            // Preserve the familiar central calibration. The outer bands reach past the lines.
            double side=Math.Min(.5,Math.Abs(u-.5));
            double x=side<=.34?Wide*side/.34:Wide+(MaxX-Wide)*(side-.34)/.16;
            double z=v<=.84?Front+(Back-Front)*Math.Max(0,(v-.16)/.68):
                Back+(MaxZ-Back)*Math.Min(1,(v-.84)/.16);
            return new V3(u<.5?-x:x,0,z);
        }
        public static V3 Smart(Shot kind,double direction)
        {
            double x=Math.Max(-1,Math.Min(1,direction))*1.86;
            return new V3(x,0,kind==Shot.Clear?5.88:kind==Shot.Drop?1.78:4.64);
        }
    }
}
