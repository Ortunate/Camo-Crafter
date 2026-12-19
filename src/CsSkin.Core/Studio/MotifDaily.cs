using System;
namespace CsSkin.Core
{
    internal static class MotifDaily
    {
        private static float D(float u,float v,float x,float y) { float a=(u-x)*1.4f,b=v-y; return a*a+b*b; }
        private static bool Box(float u,float v,float a,float b,float c,float d)=>u>=a&&v>=b&&u<=c&&v<=d;
        private static bool Ring(float d,float inner,float outer)=>d>=inner&&d<=outer;
        internal static int Sample(int variant,float u,float v,uint seed,bool tiny)
        {
            switch(variant)
            {
                case 0: // Overlapping soda rings.
                    if(Ring(D(u,v,.38f,.42f),tiny?.018f:.031f,.081f)||
                       Ring(D(u,v,.61f,.60f),tiny?.023f:.046f,.103f))return 2;
                    return D(u,v,.51f,.52f)<.22f?1:0;
                case 1: // Mended apron: crooked patch with running perimeter stitches.
                    float x=u+(v-.5f)*.19f;
                    if(!Box(x,v,.27f,.23f,.75f,.79f))return 0;
                    if((v<.35f||v>.66f||x<.36f||x>.65f) &&
                       (tiny||((int)((x+v)*14)&1)==0))return 2;
                    return 1;
                case 2: // Greenhouse runner with alternating pointed leaves.
                    float spine=.52f+(u-.5f)*.34f;
                    if(Math.Abs(v-spine)<.075f&&u>.12f&&u<.90f)return 2;
                    int leaf=(int)(u*(tiny?3:5));
                    float tip=u*(tiny?3:5)-leaf;
                    return u>.2f&&u<.86f&&Math.Abs(v-spine-((leaf&1)==0?.19f:-.19f))<.13f*(1-Math.Abs(tip-.5f)*2)?1:0;
                case 3: // Canteen weave, broad warp over one narrow weft.
                    bool warp=(u>.21f&&u<.39f)||(u>.62f&&u<.79f);
                    bool weft=(v>.31f&&v<.48f)||(!tiny&&v>.70f&&v<.78f);
                    return warp&&weft?2:warp||weft?1:0;
                case 4: // Record: semicircular grooves terminated by a single label.
                    float d=D(u,v,.12f,.52f);
                    if(d<.067f)return 2;
                    if(d>.53f)return 0;
                    return tiny||((int)(Math.Sqrt(d)*17)&1)==0?1:0;
                case 5: // Sewing-box jump stitch, crossing a neatly recessed seam.
                    float line=.23f+.51f*u;
                    if(Math.Abs(v-line)<.050f)return 1;
                    if(u>.15f&&u<.86f&&((int)(u*(tiny?5:8))&1)==1&&
                       Math.Abs(v-line-.11f)<(tiny?.11f:.075f))return 2;
                    return 0;
                case 6: // Offset paper pinwheel; angular negative-space cuts.
                    float px=(u-.57f)*1.56f,py=v-.46f;
                    if(px*px+py*py>.20f)return 0;
                    if(Math.Abs(px)+Math.Abs(py)<.105f)return 2;
                    if(Math.Abs(px)>Math.Abs(py)*1.6f)return px*py>0?2:1;
                    return px*py>0?0:1;
                case 7: // Ticket roll: notches interrupt a continuous paper strip.
                    if(v>.23f&&v<.78f&&u>.12f&&u<.87f)
                    {
                        if((v<.35f||v>.65f)&&((int)(u*(tiny?8:13))&1)==0)return 3;
                        if(Box(u,v,.48f,.42f,.75f,.61f))return 2;
                        return 1;
                    }
                    return 0;
                default:return 0;
            }
        }
    }
}
