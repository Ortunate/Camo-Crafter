using System;

namespace CsSkin.Core
{
    // Hand-authored pigment islands for fictional game sprites, in local panel coordinates.
    internal static class StudioOrganicR3
    {
        internal static readonly uint[][] Colors={
            new uint[]{0x36454C,0x586C75,0xB3C3C1,0xE3DFB8},
            new uint[]{0x373F3B,0x6D7956,0x9C965E,0xD1B881},
            new uint[]{0x2F3D45,0x536D76,0x245965,0xC79265},
            new uint[]{0x3E5860,0x8A9F8E,0x78B4A5,0xD4D6B6},
            new uint[]{0x46414A,0x756668,0x9D8580,0xCCAD97},
            new uint[]{0x393A41,0x5C6A6F,0x748D83,0xB1B88F},
            new uint[]{0x334842,0x617554,0x849866,0xBDC58B},
            new uint[]{0x413B50,0x736B77,0x9C9682,0xD4BD90}
        };
        internal static readonly int[] Layouts={0,3,4,5,0,2,3,1};
        internal static bool Fixed(int n)=>n==1||n==5;
        private static float Abs(float x)=>Math.Abs(x);
        private static float Sq(float x)=>x*x;
        private static float Oval(float x,float y,float a,float b,float w,float h)=>Sq((x-a)/w)+Sq((y-b)/h);
        private static float Corner(float u,float v)=>Abs(u)+Abs(v);
        internal static byte Sample(int n,float u,float v,float phase,bool rare,bool compact)
        {
            float x=u-.5f,y=v-.5f;
            switch(n)
            {
                case 0: // Frost: wide low fields with a warm cleft between them.
                    x-=phase*.38f;
                    float crust=.16f*Sq(x+.1f)-.18f+.14f*x;
                    if(y<crust+(compact?.105f:.065f))
                    {
                        if(x>.05f&&x<.35f&&y>crust-.045f)return 3;
                        return y<crust-.105f?(byte)1:(byte)2;
                    }
                    if(Oval(x,y,-.17f,.16f,.37f,compact?.19f:.14f)<1f)return 1;
                    if(rare&&Oval(x,y,.34f,.12f,.14f,.23f)<1)return 3;
                    return 0;
                case 1: // Reed: sparse pointed leaves cross, with pale tips.
                    float curl=y-.47f*x;
                    if(Abs(curl)<.062f+(.5f-Abs(x))*.16f && x>-.43f&&x<.34f)
                        return x>.16f?(byte)3:(byte)2;
                    if(x>-.08f&&x<.44f&&Abs(y+.76f*x-.10f)<.056f+(.5f-Abs(x))*.14f)return 1;
                    return !compact&&x<-.16f&&Abs(y+.82f*x+.15f)<.085f?(byte)1:(byte)0;
                case 2: // Tiger tide: paired unequal curved ribbons.
                    float flow=y+Sq(x+.17f)*.70f-phase*.38f;
                    if(Abs(flow+.15f)<.10f && x<.42f)return 2;
                    if(Abs(flow-.16f+.14f*x)<.060f&&x>-.42f)return 3;
                    return rare&&x>.12f&&Abs(flow-.34f)<.045f?(byte)1:(byte)0;
                case 3: // Salt lake: irregular island with a narrow salt rim.
                    x-=phase*.27f;
                    float coast=Math.Min(Oval(x,y,-.15f,-.04f,.31f,.35f),
                        Oval(x,y,.16f,.11f,rare?.34f:.25f,.24f));
                    if(coast<.63f)return 2;
                    if(coast<1.12f)return 3;
                    return coast<1.42f?(byte)1:(byte)0;
                case 4: // Scree: several clean angular clusters rather than scattered noise.
                    x-=phase*.32f;
                    if(Corner((x+.20f)*1.2f,(y-.15f)+(x+.20f)*.52f)<.265f)return y>.10f?(byte)2:(byte)1;
                    if(Corner((x-.15f)*1.1f,y+.20f-(x-.15f)*.26f)<.22f)return 1;
                    return (rare||!compact)&&Corner((x-.34f)*1.3f,y-.23f)<.14f?(byte)3:(byte)0;
                case 5: // Shed: open hooked scales with staggered spacing.
                    float a=Oval(x,y,-.23f,.09f,.24f,.31f),b=Oval(x,y,.23f,-.07f,.20f,.34f);
                    if(a<1f&&a>.46f&&y<.24f)return 2;
                    if(b<1f&&b>.44f&&y>.02f-.26f)return 3;
                    return a<.48f||b<.44f?(byte)1:(byte)0;
                case 6: // Shade canopy: broad overlapping silhouette with a deep overlap.
                    y-=phase*.22f;
                    bool left=Oval(x,y,-.29f,-.04f,.43f,.38f)<1f;
                    bool right=Oval(x,y,.22f,.18f,rare?.43f:.35f,.36f)<1f;
                    if(left&&right)return 3;
                    return left?(byte)1:right?(byte)2:(byte)0;
                case 7: // Spores: one mother shape and two independently placed satellites.
                    x-=phase*.30f;
                    if(Oval(x,y,-.14f,.02f,.28f,.37f)<1f)return y>.18f?(byte)1:(byte)2;
                    if(Oval(x,y,.23f,-.22f,.13f,.15f)<1f)return 3;
                    if(Oval(x,y,.28f,.27f,.13f,.14f)<1f)return 1;
                    return rare&&!compact&&Oval(x,y,-.42f,-.33f,.08f,.11f)<1f?(byte)3:(byte)0;
                default:return 0;
            }
        }
    }
}
