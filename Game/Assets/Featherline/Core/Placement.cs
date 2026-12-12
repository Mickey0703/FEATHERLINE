using System;
namespace Featherline
{
    // Coordinates in metres. The far half of the court is always +Z.
    public static class Placement
    {
        public const double Wide=2.22, Front=1.22, Back=6.16;
        public static bool TryDirect(double x,double z,ref V3 current)
        {
            if(!(Math.Abs(x)<=Flight.HalfWidth && z>0 && z<=Flight.End))return false;
            current=new V3(x,0,z);
            return true;
        }
        public static V3 Precision(double u,double v)
        {
            // The centre 68% of the screen covers the court, independent of the camera.
            u=Math.Max(0,Math.Min(1,(u-.16)/.68));
            v=Math.Max(0,Math.Min(1,(v-.16)/.68));
            return new V3((2*u-1)*Wide,0,Front+(Back-Front)*v);
        }
        public static V3 Smart(Shot kind,double direction)
        {
            double x=Math.Max(-1,Math.Min(1,direction))*1.86;
            return new V3(x,0,kind==Shot.Clear?5.88:kind==Shot.Drop?1.78:4.64);
        }
    }
}
