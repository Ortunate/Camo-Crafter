using System;

namespace CsSkin.Core
{
    // Procedural glaze on the caller's already paintable material coordinates.
    // Fixed seed controls the motif's birth, not its wear. Exposure is explicit.
    internal static class StudioCeramicR3
    {
        internal static readonly uint[][] Colors =
        {
            new uint[]{0x778E87,0x374E46,0xD5DDC6,0x6F807C}, // Salt
            new uint[]{0x80524B,0xA45F57,0xD37966,0x72453F}, // Coral
            new uint[]{0x4D7669,0x789B86,0xC0CAB0,0x52695F}, // Celadon
            new uint[]{0xA3B4BD,0x718CA7,0x35537F,0x748D99}, // Cobalt
            new uint[]{0x9C633D,0x60452F,0xC99654,0x886241}, // Honey
            new uint[]{0x705C79,0x9682A3,0xC2ABCC,0x786680}, // Lilac
            new uint[]{0x30394A,0x1F2736,0xD4D3BA,0x656B71}, // Ink
            new uint[]{0x62452F,0xA2764F,0xDDC7A0,0x66442D}  // Tea
        };
        internal static readonly int[] Layouts={0,1,1,0,2,1,1,2};
        internal static bool Fixed(int n)=>false;

        private static float Sq(float x)=>x*x;
        private static bool B(float x,float at,float half)=>Math.Abs(x-at)<half;
        private static bool E(float u,float v,float x,float y,float a,float b)
            =>Sq((u-x)/a)+Sq((v-y)/b)<1;
        private static float Jitter(uint seed,uint key)
        {
            unchecked
            {
                uint x=seed+0x9e3779b9u*key;
                x^=x>>16;x*=0x7feb352du;x^=x>>15;x*=0x846ca68bu;x^=x>>16;
                return (x&1023)/1023f-.5f;
            }
        }

        internal static int Sample(int variant,float u,float v,uint seed,bool tiny)
        {
            float drift=Jitter(seed,(uint)variant+1u)*(tiny?.034f:.08f);
            float skew=Jitter(seed,(uint)variant+11u)*.11f;
            switch(variant)
            {
                case 0: // Salt collects in two opposed asymmetric rim pockets.
                    float left=u+drift,right=1-u+drift;
                    float rim=tiny?.37f:.27f;
                    bool bottom=left<.41f && v<rim*(1-Sq(left/.47f));
                    bool top=right<.35f && 1-v<(rim+.05f)*(1-Sq(right/.40f));
                    if (bottom||top) return (bottom?v:1-v)<(tiny?.082f:.083f)?1:2;
                    return 0;
                case 1: // One heavy fired drip and two shorter drips.
                    float drop=u-drift+(v-.32f)*skew;
                    if(E(drop,v,.47f,.33f,tiny?.116f:.071f,.40f))return 2;
                    if(!tiny && (E(drop,v,.25f,.13f,.049f,.23f)||
                        E(drop,v,.72f,.13f,.059f,.17f)))return 2;
                    return v<.085f?1:0;
                case 2: // Principal branch keeps its Y; sparse secondary crazing follows it.
                    float root=.42f+drift, center=.48f+skew;
                    float w=tiny?.087f:.034f, d=root-u;
                    if(d>0)
                    {
                        if(B(v,center-.56f*d,w)||B(v,center+.50f*d,w))return 2;
                        if(!tiny&&d>.23f&&B(v,center+.56f*d-.55f*(d-.23f),.016f))return 1;
                    }
                    else
                    {
                        if(B(v,center-d*.17f,w))return 2;
                        if(!tiny && u>.65f && u<.90f &&
                            B(v,center+.50f*(u-.65f)-.045f,.017f))return 1;
                    }
                    return 0;
                case 3: // A single cobalt corner turns decisively on off-white porcelain.
                    float end=.81f+drift, rail=.20f+skew;
                    if((u>.52f+drift&&v<rail+(tiny?.10f:0))||
                        (u>end&&v<.69f))return 2;
                    return !tiny&&(u>end-.055f&&v<.72f ||
                        u>.56f+drift&&B(v,rail,.035f))?1:0;
                case 4: // Honey glaze sinks below a curved meniscus.
                    float amber=.78f-.18f*(1-4*Sq(u-.50f-drift))+skew*(u-.50f);
                    return v>amber+(tiny?.095f:.088f)?1:v>amber-(tiny?.07f:.04f)?2:0;
                case 5: // Overlapping lilac petals leave the body unglazed in one scallop.
                    if(E(u,v,.30f+drift,-.023f,tiny?.21f:.166f,.52f+skew)||
                       E(u,v,.69f+drift,-.043f,tiny?.20f:.207f,.46f-skew))return 2;
                    return v<.27f-skew*.5f?1:0;
                case 6: // One ivory crescent is cut by an eccentric dark disc.
                    if(E(u,v,.53f+drift,.55f,tiny?.37f:.31f,.55f)&&
                        !E(u,v,.42f+drift,.30f+skew,tiny?.30f:.275f,.47f))return 2;
                    return u<.27f+drift?1:0;
                case 7: // Thin, step-edged slip above clay; don't blend the exposed foot.
                    float seam=.25f+(u<.31f+drift?.075f:u<.67f+drift?-.048f:.027f);
                    if(v<seam)return 2;
                    return v>(tiny?.73f:.83f)+skew*.25f?3:1;
                default:return 0;
            }
        }

        internal static float GlazeLight(int variant,float u,float v,uint seed,int shade,bool tiny)
        {
            // Restrained stepped lighting; a tiny glaze gets no micro-crazing.
            // Never call this to change exposure, protected regions, or alpha.
            switch(variant)
            {
                case 0: return v<.16f||v>.84f?.90f:1.02f;
                case 1: return v<.26f?1.05f:v>.62f?.94f:1f;
                case 2:
                    if(!tiny && shade>=3 && u>.22f && u<.83f &&
                        B(v,.67f+(u-.5f)*.50f+Jitter(seed,43u)*.07f,.017f))
                        return .91f;
                    return 1f;
                case 3: return shade>=5?1.04f:1f;
                case 4: return v>.74f?.90f:v>.55f?1.06f:1f;
                case 5: return v<.38f?1.02f:.97f;
                case 6: return v>.53f?.93f:1f;
                case 7: return v<.30f?1.04f:.94f;
                default: return 1f;
            }
        }
    }
}
