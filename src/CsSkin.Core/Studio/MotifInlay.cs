using System;
namespace CsSkin.Core
{
    internal static class MotifInlay
    {
        internal static int Sample(int variant,float u,float v,uint seed,bool tiny)
        {
            float x=u-.5f,y=v-.5f;
            float q=x*x+y*y;
            float eye=x*x*.68f+y*y*1.7f;
            return variant switch
            {
                0 => eye<(tiny?.031f:.023f)?0:eye<(tiny?.115f:.085f)?2:eye<.151f?1:0,
                1 => Math.Abs(y+.45f*x-.04f)<(tiny?.080f:.026f)?0:
                    (tiny ? (x+y>.17f?2:1) : (y>.10f+x*.38f&&x>-.22f?2:x<-.20f+y*.60f?0:1)),
                2 => Math.Abs(x+.20f*y)<(tiny?.115f:.038f)||
                    (!tiny&&y<.10f&&Math.Abs(Math.Abs(x)-(.22f-.62f*y))<.035f)?2:1,
                3 => tiny ? (Math.Abs(x)+Math.Abs(y)<.31f&&x<.15f?2:0)
                    : (Math.Abs(((u*3+v*2)%1)-.50f)+Math.Abs(((u*3-v*2+2)%1)-.50f)<.38f && !(x>.15f&&y>.12f)?2:1),
                4 => y<.04f&&q<(tiny?.10f:.075f)?2:
                    y<0&&q<.21f&&(!tiny&&Math.Cos(Math.Atan2(y,x)*9)>.30)?1:0,
                5 => tiny ? (Math.Abs(y)<.20f&&(Math.Abs(x+.23f)<.13f||Math.Abs(x-.20f)<.20f)?2:0)
                    : ((x+.31f)*(x+.31f)+y*y<.021f||(x+.02f)*(x+.02f)+(y+.10f)*(y+.10f)<.041f||(x-.28f)*(x-.28f)+(y-.06f)*(y-.06f)<.025f?2:0),
                6 => Math.Abs(x)+Math.Max(0,y)*(tiny?.64f:1.06f)<.32f&&y>-.25f
                    ? Math.Abs(x)+Math.Max(0,y)<.18f&&y>-.12f?1:2 :0,
                7 => Math.Abs(x+.26f*y)<.044f||Math.Abs(y-.08f)<.060f?0:
                    (tiny?x<-.03f&&y<.00f:x<-.03f&&x>-.38f&&y<.03f&&y>-.36f)?2:1,
                _ => 0
            };
        }
    }
}
