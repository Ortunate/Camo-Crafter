using System;

namespace CsSkin.Core
{
    internal static class MotifIndustrial
    {
        private static float Fr(float x)=>x-(float)Math.Floor(x);
        private static bool B(float n,float c,float w)=>Math.Abs(n-c)<w;
        private static float R(float u,float v,float x,float y)=> (float)Math.Sqrt((u-x)*(u-x)+(v-y)*(v-y));
        internal static int Sample(int variant,float u,float v,uint seed,bool tiny)
        {
            if(tiny)
            {
                switch(variant)
                {
                    case 0:return Math.Abs(u-.50f)+.64f*Math.Abs(v-.51f)<.36f?(v<.30f?2:1):0;
                    case 1:return B(v,.43f,.13f)||u>.46f&&B(v,.45f+.82f*(u-.46f),.11f)?2:0;
                    case 2:return u>.21f&&u<.47f&&v>.16f||u>.57f&&u<.75f&&v>.43f?2:0;
                    case 3:return B(v+.27f*u,.65f,.14f)?2:B(v+.27f*u,.80f,.18f)?1:0;
                    case 4:return u>.63f&&v>.21f&&v<.58f?2:u>.20f&&u<.36f&&v>.21f&&v<.58f?1:0;
                    case 5:return u+v*.63f<.71f?2:u-v*.53f>.32f?1:0;
                    case 6:return B(R(u,v,.38f,.19f),.55f,.12f)?2:B(R(u,v,.38f,.19f),.35f,.11f)?1:0;
                    case 7:return u>.38f&&u<.83f&&v>.21f&&v<.77f?(u>.59f&&v>.5f?3:2):0;
                    default:return 0;
                }
            }
            switch(variant)
            {
                case 0: // Tiles: staggered hexagonal panels with a lit flat.
                case 7: // Honeycomb: broken end opens onto dark substrate.
                    float yy=v*3.25f;
                    float x=Fr(u*5f+.5f*((int)yy&1))-.5f,y=Fr(yy)-.5f;
                    float edge=Math.Max(Math.Abs(y),Math.Abs(x)*.78f+Math.Abs(y)*.49f);
                    if(variant==7&&u>.62f+.20f*v&&v>.36f)return edge<.34f?3:2;
                    return edge>.44f?0:y<-.30f?2:1;
                case 1: // Harness: two parallel lines and one branch from each.
                    if(B(v,.33f,.05f)||u>.39f&&B(v,.33f+(u-.39f)*.46f,.055f))return 2;
                    return B(v,.54f,.05f)||u>.61f&&B(v,.54f+(u-.61f)*.76f,.06f)?1:0;
                case 2: // Radiator: fins grow shorter and more closely spaced.
                    float q=u*(3.4f+1.6f*u);
                    return Fr(q)<.39f&&v>.16f+.52f*u&&v<.85f?2:v>.79f?1:0;
                case 3: // Bead: ordered crescent welds.
                    float z=Fr(u*6f)-.5f;
                    return B(v,.45f+.72f*z*z,.059f)?2:B(v,.55f+.79f*z*z,.092f)?1:0;
                case 4: // Beacon: two separated apertures with a quiet endcap.
                    if(v>.32f&&v<.59f&&(B(u,.29f,.07f)||B(u,.67f,.11f)))return 2;
                    return v>.25f&&v<.68f&&u>.15f&&u<.85f?1:0;
                case 5: // Folded sail: alternate triangular facets across an axis.
                    float f=Fr(u*3.15f);
                    return v<f*.72f+.13f ? (v<f*.72f-.02f?2:1) : v>.87f-f*.41f?1:0;
                case 6: // Orbit ring: two offset arcs with different radii.
                    return B(R(u,v,.36f,.24f),.44f,.056f)&&u>.27f?2:B(R(u,v,.61f,.53f),.29f,.064f)&&v>.27f?1:0;
                default:return 0;
            }
        }
    }
}
