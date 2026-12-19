using System;
namespace CsSkin.Core
{
    internal static class MotifStencil
    {
        internal static int Sample(int variant,float u,float v,uint seed,bool tiny)
        {
            float x=u-.5f,y=v-.5f;
            float q=x*x+y*y;
            return variant switch
            {
                // Negative shapes mimic masked ink, not holes in the sprite.
                0 => tiny ? (Math.Abs(x+.13f)<.112f&&y>-.30f&&y<.22f||y>.05f&&y<.29f&&x>-.25f&&x<.24f ? 2 : 0)
                    : (q>.083f&&q<.168f&& (y>-.06f||x<-.19f) || x<-.20f&&x>-.34f&&y<0 ? 3 : 0),
                1 => tiny ? (Math.Abs(y)<.14f&&Math.Abs(x)>.11f ? 2 : 0)
                    : (Math.Abs(y+Math.Max(0,.25f-Math.Abs(x))*.65f)<.065f&&Math.Abs(x)<.44f ? 2 : Math.Abs(x)<.09f ? 3 : 0),
                2 => tiny ? (q<.095f&&q>.023f ? 2 : 0)
                    : (q<.15f&&q>.026f&&Math.Cos(Math.Atan2(y,x)*3)>.12 ? 3 : 0),
                3 => tiny ? (Math.Abs(x)<.30f&&Math.Abs(y)<.22f ? 2 : 0)
                    : (Math.Abs(x+.22f)<.18f&&Math.Abs(y)<.26f || Math.Abs(x-.24f)<.11f&&Math.Abs(y+.09f)<.17f ? 3 : 1),
                4 => tiny ? (q<.135f&&(x+.12f)*(x+.12f)+y*y>.083f ? 2 : 0)
                    : (Math.Pow((u*3)%1-.50f,2)+y*y<.095f && ((u*3)%1>.23f+(int)(u*3)*.13f) ? 3 : 1),
                5 => tiny ? (Math.Abs(y)<.10f&&x<.32f&&x>-.27f || x>.10f&&x<.30f&&Math.Abs(y)<.28f ? 2 : 0)
                    : (Math.Abs(y+.19f)<.09f&&Math.Abs(x)<.42f || Math.Abs(x+.15f)<.09f&&y<.33f&&y>-.23f || x>.28f&&q<.206f ? 3 : 0),
                6 => tiny ? (Math.Abs(y)<.16f && Math.Abs((u*3)%1-.5f)<.22f ? 2 : 0)
                    : (Math.Pow((u*4+(y>0?.5f:0))%1-.5f,2)+Math.Pow(Math.Abs(y)-.22f,2)<.05f ? 3 : 1),
                7 => (Math.Abs(x)>.11f&&Math.Abs(y)<Math.Abs(x)*(tiny?.64f:.91f) && Math.Abs(y)>(tiny?0:Math.Abs(x)*.33f) ? 2 : 0),
                _ => 0
            };
        }
    }
}
