using System;

namespace CsSkin.Core
{
    // Shared gun/attachment palette. Geometry and protected materials belong to
    // source profiles; this class never decides whether a pixel is paintable.
    public static class FirearmPigments
    {
        private static CosmeticPixel RGB(int r,int g,int b)=>new CosmeticPixel(r/255f,g/255f,b/255f);
        private static CosmeticPixel Mix(CosmeticPixel a,CosmeticPixel b,float t)=>new CosmeticPixel(a.R+(b.R-a.R)*t,a.G+(b.G-a.G)*t,a.B+(b.B-a.B)*t);
        private static float Hash(uint seed,int x,int y){unchecked{uint n=seed^(uint)x*73856093u^(uint)y*19349663u;n^=n>>16;n*=0x7feb352du;n^=n>>15;return (n&65535)/65535f;}}
        private static float Field(uint seed,float x,float y)
        {int a=(int)Math.Floor(x),b=(int)Math.Floor(y);float u=x-a,v=y-b;u=u*u*(3-2*u);v=v*v*(3-2*v);return (Hash(seed,a,b)*(1-u)+Hash(seed,a+1,b)*u)*(1-v)+(Hash(seed,a,b+1)*(1-u)+Hash(seed,a+1,b+1)*u)*v;}
        public static CosmeticPixel Sample(string skin,uint seed,int x,int y,bool secondary,bool panel,bool accent) =>
            Sample(skin,seed,x,y,secondary,panel,accent,MeshTint.Standard);
        internal static CosmeticPixel Sample(string skin,uint seed,int x,int y,bool secondary,bool panel,bool accent,MeshTint tint)
        {
            switch(skin)
            {
                case "mesh":
                    float field=Field(seed^0xD34B79C1u,x/8f,y/6f);
                    var paint=field<.38f?RGB(81,88,59):field<.64f?RGB(133,133,94):RGB(166,157,112);
                    var thread=RGB(58,68,49);
                    var grip=RGB(64,70,52);
                    if (tint==MeshTint.Dark)
                    {
                        paint=field<.38f?RGB(51,65,64):field<.64f?RGB(78,93,85):RGB(117,125,96);
                        thread=RGB(35,49,53); grip=RGB(46,60,61);
                    }
                    else if (tint==MeshTint.Light)
                    {
                        paint=field<.38f?RGB(128,132,94):field<.64f?RGB(171,163,117):RGB(204,186,134);
                        thread=RGB(90,98,73); grip=RGB(104,105,77);
                    }
                    int shift=(int)(seed%7);
                    if((x+y+shift)%9==0 || (x-y+144+shift)%9==0)paint=Mix(paint,thread,secondary?.28f:.45f);
                    return secondary?Mix(paint,grip,.12f):paint;
                case "elite":return panel?RGB(155,127,80):accent?RGB(192,156,94):secondary?RGB(62,74,86):RGB(72,84,96);
                default:return accent?RGB(173,48,53):secondary?RGB(60,69,81):RGB(65,73,85);
            }
        }
    }
}
