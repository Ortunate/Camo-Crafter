using System;
namespace CsSkin.Core
{
    internal static class MotifTopo
    {
        internal static int Sample(int variant,float u,float v,uint seed,bool tiny)
        {
            float x=u-.5f,y=v-.5f;
            if(tiny) return variant switch {
                0=>Math.Abs(x)+Math.Abs(y)*.38f<.13f?0:Math.Abs(x)+Math.Abs(y)*.38f<.29f?2:1,
                1=>Math.Min(Math.Abs(x+.21f),Math.Abs(x-.18f))<.10f?2:v>.56f?1:0,
                2=>Math.Abs(y+x*.60f)<.14f?3:Math.Abs(y+x*.60f)<.28f?2:0,
                3=>u<.61f?(v<.59f?2:1):0,
                4=>Math.Abs(y)<.10f+Math.Max(0,x)*.75f?2:v>.65f?1:0,
                5=>Math.Abs(x-y*.25f)<.10f?0:Math.Abs(x-y*.25f)<.28f?2:1,
                6=>Math.Abs(x)+Math.Abs(y)*.42f<.29f&&(u<.57f||v<.45f)?2:0,
                _=>u>v*.55f+.32f&&u+v<1.42f?2:0};
            switch(variant)
            {
                case 0:
                    float crater=(u-.45f)*(u-.45f)+y*y*.69f;
                    return crater<.022f?0:crater<.058f?2:crater<.095f?1:0;
                case 1:
                    float p1=Math.Abs(u-.31f)*1.42f+Math.Abs(v-.38f)*.71f;
                    float p2=Math.Abs(u-.68f)*1.38f+Math.Abs(v-.63f)*.61f;
                    float p=Math.Min(p1,p2);
                    return p<.17f?2:p<.37f?1:0;
                case 2:
                    float canyon=y-.21f*(float)Math.Sin(u*4.7f);
                    return Math.Abs(canyon)<.089f?3:Math.Abs(canyon)<.163f?2:canyon>0?1:0;
                case 3:
                    float shelf=u+v*.23f;
                    if(shelf>.80f)return 0;
                    return Math.Abs(v+u*.16f-.32f)<.053f||Math.Abs(v-u*.12f-.70f)<.056f?2:1;
                case 4:
                    float fan=Math.Max(0f,u-.42f);
                    return Math.Abs(Math.Abs(y)-fan*.62f)<.063f||Math.Abs(y-fan*.08f)<.047f?2:
                        Math.Abs(y)<fan*.81f+.06f?1:0;
                case 5:
                    float gap=x-y*.26f;
                    return Math.Abs(gap)<.075f?3:gap<-.25f||gap>.23f?1:2;
                case 6:
                    float a=(float)Math.Atan2(y,x);
                    float radius=(float)Math.Sqrt(x*x+y*y);
                    return Math.Abs(radius-(.22f+.060f*a))<.057f?2:radius>.35f?1:0;
                default:
                    if(u<v*.65f+.20f||u>.86f||u+v>1.58f)return 0;
                    return Math.Abs(((u+v*.25f)*6f%1f)-.5f)<.15f||Math.Abs((v*4f%1f)-.5f)<.11f?2:1;
            }
        }
    }
}
