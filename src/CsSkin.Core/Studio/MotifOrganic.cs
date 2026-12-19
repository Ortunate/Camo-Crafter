using System;

namespace CsSkin.Core
{
    // Decorative, stationary pixel motifs, not real camouflage designs.
    internal static class MotifOrganic
    {
        private static float Sq(float f)=>f*f;
        private static bool E(float u,float v,float x,float y,float a,float b)=>Sq((u-x)/a)+Sq((v-y)/b)<1;
        private static bool B(float n,float c,float w)=>Math.Abs(n-c)<w;
        internal static int Sample(int variant,float u,float v,uint seed,bool tiny)
        {
            if(tiny)
            {
                switch(variant)
                {
                    case 0:return E(u,v,.46f,.46f,.36f,.25f)?2:v>.59f?1:0;
                    case 1:return B(v+.9f*u,.74f,.14f)?2:B(v-.62f*u,.18f,.15f)?1:0;
                    case 2:return B(v+.33f*u,.48f,.13f)||B(v-.43f*u,.54f,.15f)?2:0;
                    case 3:return E(u,v,.55f,.50f,.29f,.30f)?E(u,v,.55f,.50f,.16f,.17f)?0:2:v>.68f?1:0;
                    case 4:return Math.Abs(u-.50f)+.65f*Math.Abs(v-.46f)<.24f?2:v>.61f&&u<.68f?1:0;
                    case 5:return v>.30f&&v<.43f+Math.Abs(u-.57f)*.7f&&u>.27f&&u<.86f?2:v>.6f?1:0;
                    case 6:return E(u,v,.14f,.27f,.60f,.51f)?1:E(u,v,.85f,.20f,.51f,.52f)?2:0;
                    case 7:return E(u,v,.45f,.51f,.15f,.27f)||E(u,v,.77f,.30f,.09f,.12f)?2:0;
                    default:return 0;
                }
            }
            switch(variant)
            {
                case 0: // Permafrost: wide overlapping sills, one cool crest.
                    if(E(u,v,.42f,.31f,.29f,.13f))return 2;
                    return E(u,v,.18f,.36f,.57f,.24f)||E(u,v,.85f,.63f,.33f,.21f)?1:0;
                case 1: // Reed: paired tapered leaves cross a quiet lower blade.
                    if (u>.16f&&u<.81f&&B(v+.81f*u,.79f,.125f*(1-Math.Abs(u-.49f)*2)))return 2;
                    return u>.22f&&u<.91f&&B(v-.67f*u,.14f,.17f*(1-Math.Abs(u-.54f)*2))?1:0;
                case 2: // Tiger tide: three unequal bending bands.
                    float line=v+.16f*(float)Math.Cos(u*7f);
                    return B(line,.28f,.08f+u*.11f)?2:B(line,.62f,.07f)||B(line,.91f,.045f)?1:0;
                case 3: // Salt lake: alternating rim thickness with quiet interior.
                    float ring=Sq((u-.57f)/.40f)+Sq((v-.49f)/.32f);
                    return ring>.48f&&ring<1+.18f*(float)Math.Sin(u*16f)?2:E(u,v,.24f,.73f,.23f,.17f)?1:0;
                case 4: // Scree: angular large chip and two smaller scales.
                    if(Math.Abs(u-.60f)+.6f*Math.Abs(v-.58f)<.25f)return 2;
                    return Math.Abs(u-.29f)+1.12f*Math.Abs(v-.31f)<.18f||Math.Abs(u-.85f)+.58f*Math.Abs(v-.18f)<.12f?1:0;
                case 5: // Shed scale: splayed, open arcs become denser to the end.
                    float axis=u*(2.4f+u*2.1f);float side=axis-(float)Math.Floor(axis);
                    return side>.17f&&side<.85f&&B(v,.32f+.56f*Math.Abs(side-.48f),.075f)?2:v>.66f?1:0;
                case 6: // Grown canopy: two shadow masses with a separate light gap.
                    if(E(u,v,.21f,.25f,.47f,.49f))return 1;
                    return E(u,v,.77f,.2f,.44f,.49f)||E(u,v,.65f,.62f,.14f,.14f)?2:0;
                case 7: // Spore: a mother oval with bounded orbiting satellites.
                    float t=((int)(seed&7)-3)*.009f;
                    if(E(u,v,.46f,.53f,.15f,.24f))return 2;
                    return E(u,v,.16f+t,.46f,.058f,.09f)||E(u,v,.75f-t,.32f,.067f,.10f)||E(u,v,.76f+t,.74f,.079f,.08f)||E(u,v,.42f-t,.17f,.06f,.085f)?1:0;
                default:return 0;
            }
        }
    }
}
