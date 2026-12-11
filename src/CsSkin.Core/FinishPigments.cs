using System;

namespace CsSkin.Core
{
    // Static pixel-art material colors. Geometry, lighting and wear are supplied by
    // each weapon profile; these routines never read original finish RGB.
    internal static class FinishPigments
    {
        private static CosmeticPixel RGB(int r,int g,int b)=>new CosmeticPixel(r/255f,g/255f,b/255f);
        private static float Clamp(float x)=>Math.Max(0,Math.Min(1,x));
        private static CosmeticPixel Mix(CosmeticPixel a,CosmeticPixel b,float t)
        {t=Clamp(t);return new CosmeticPixel(a.R+(b.R-a.R)*t,a.G+(b.G-a.G)*t,a.B+(b.B-a.B)*t);}
        private static float Hash(uint seed,int x,int y)
        {unchecked{uint n=seed^(uint)x*73856093u^(uint)y*19349663u;n^=n>>16;n*=0x7feb352du;n^=n>>15;return (n&65535)/65535f;}}
        private static float Field(uint seed,float x,float y)
        {
            int a=(int)Math.Floor(x),b=(int)Math.Floor(y);float u=x-a,v=y-b;
            u=u*u*(3-2*u);v=v*v*(3-2*v);
            return (Hash(seed,a,b)*(1-u)+Hash(seed,a+1,b)*u)*(1-v)+(Hash(seed,a,b+1)*(1-u)+Hash(seed,a+1,b+1)*u)*v;
        }
        internal static CosmeticPixel Rust(uint seed,int x,int y,float scale)
        {
            // Dense oxide grain and muted brown transitions, not black islands with
            // hot orange edges. Fine texture is distributed across the whole finish.
            float grain=Hash(seed^0x691D45C3u,x,y);
            float oxide=.40f*Field(seed^0x8657293Bu,x/scale,y/4f)
                +.35f*Field(seed^0x317A25C9u,x/1.8f,y/1.8f)+.25f*grain;
            float step=(float)Math.Round(Clamp((oxide-.15f)/.70f)*6)/6;
            var color=Mix(RGB(94,70,54),RGB(151,109,78),step);
            if(grain>.94f)color=Mix(color,RGB(166,126,91),.38f);
            if(grain<.055f)color=Mix(color,RGB(75,62,52),.38f);
            return color;
        }
        internal static CosmeticPixel Sapphire(uint seed,float u,float v,float tilt)
        {
            u=Clamp(u);v=Clamp(v);
            float shift=(Hash(seed^0x62AF139Du,0,0)-.5f)*.12f;
            float plane=u+tilt*(v-.5f)*.45f+shift;
            // Three broad blue/indigo planes give depth. Reflection fills an area;
            // no sinusoidal stripe or bright boundary line is drawn.
            float depth=plane<.31f?.27f+.20f*(1-v):plane>.73f?.18f+.18f*(1-v):.53f+.22f*(1-v);
            var color=Mix(RGB(16,24,68),RGB(48,78,164),depth);
            float a=Clamp(1-Math.Abs(u-(.35f-shift))/.27f);
            float b=Clamp(1-Math.Abs(v-.22f)/.72f);
            float reflection=a*a*b*b;
            color=Mix(color,RGB(109,143,211),reflection*.72f);
            // A restrained second face reflection, softer than the primary one.
            float secondary=Clamp(1-Math.Abs(u-.78f)/.18f)*Clamp(1-v/.6f);
            return Mix(color,RGB(68,99,178),secondary*.28f);
        }
    }
}
