using System;

namespace CsSkin.Core
{
    // Display-only, material-local pixel art. The caller owns masks and wear.
    internal static class StudioFacetedR3
    {
        internal static readonly uint[][] Colors =
        {
            new uint[]{0x47252A,0x91413C,0xE97A4D,0xFFF0AE}, // kiln: glazed oxblood and hot window
            new uint[]{0x18373A,0x397064,0x69A38C,0xC6E2B0}, // juniper: oxidized layered green
            new uint[]{0x413A68,0x8A70A2,0xAFD6D3,0xFFEDCB}, // nacre: lilac shadow and mother-of-pearl
            new uint[]{0x4C3036,0x995044,0xD99775,0xFFDAA7}, // rose bronze: warm bevel
            new uint[]{0x49392A,0x775734,0xCC9A52,0xFFDD91}, // hammered ochre foil
            new uint[]{0x172C54,0x285D8A,0x369EAF,0xB8F7D1}, // lagoon: blue-green curved reflection
            new uint[]{0x392A49,0x754674,0xB17A9F,0xF6C6DE}, // plum: opposing purple planes
            new uint[]{0x252C43,0x575E88,0x929AB0,0xD9DCE3}, // titanium: graphite and frontal sheen
        };

        internal static readonly int[] Layouts = {0,4,0,1,3,0,5,1};
        internal static bool Fixed(int n)=> n==3 || n==7;

        private static readonly uint[] BaseFoil = {0x66353A,0x465C49,0x726684,0x7B4C41,0x716146,0x30486B,0x59435F,0x484A5C};
        private static readonly uint[] DarkPrimer = {0x35272E,0x263631,0x383347,0x472E31,0x433A32,0x293443,0x322832,0x32323B};

        // Optional intermediate/deep artificial substrate; deterministic and independent
        // of phase, rare pattern selection and wear position. Keep native shade/alpha.
        internal static uint Underlayer(int n,bool deep)=>deep?DarkPrimer[n]:BaseFoil[n];
        private static float Abs(float f)=>Math.Abs(f);

        internal static byte Sample(int n,float u,float v,float phase,bool rare,bool compact)
        {
            // Keep seed motion bounded, and never move the two hand-set plates.
            float p=Fixed(n)?0:Math.Max(-.105f,Math.Min(.105f,phase));
            float x=u-.5f,y=v-.5f;
            switch(n)
            {
                case 0: // Enamel kiln; clipped orange trapezoid within a dark diagonal.
                    x-=p*.78f;
                    float fold=x+.37f*y;
                    if(Abs(fold)>(compact?.35f:.30f))return 0;
                    if(y<-.31f||y>.34f||Abs(fold)>.23f)return 1;
                    if(Abs(fold+.037f)<(compact?.17f:.14f)&&y>-.18f&&y<(rare?.28f:.15f))return 3;
                    return 2;
                case 1: // Three stacked leaf-shaped faces; broad tapered steps at low res.
                    x-=p*.85f;
                    if(x<-.38f||x>.38f)return 0;
                    float fan=y+.40f*x;
                    if(fan<-.19f&&fan>-.39f+(rare?.20f:.11f)*x)return 1;
                    if(fan<(compact?.13f:.09f)&&fan>(compact?-.23f:-.17f))return x<-.12f? (byte)2:(byte)3;
                    return fan<.39f-.43f*x&&fan>.12f?(byte)(compact?1:2):(byte)0;
                case 2: // Pearl chevrons: pale peak and cool, plainly separate reflection.
                    x-=p*.63f;
                    float z=y-.58f*Abs(x);
                    if(Abs(z-(rare?.09f:.025f))<(compact?.105f:.082f))return 3;
                    if(z<-.16f&&z>-.33f)return 2;
                    return z<.22f&&z>-.37f?(byte)1:(byte)0;
                case 3: // Fixed clipped bronze pentagon etched with a top/left bevel.
                    if(x<-.36f||x>.31f||y<-.36f||y>.37f||x+y<-.40f||x+.55f*y>.40f)return 0;
                    if(y>.22f&&x<.20f)return 3;
                    return x<-.18f||y>.01f||x+.5f*y<-.25f?(byte)2:(byte)1;
                case 4: // Crinkled metal foil: offset silver leaves, graphite fissures.
                    x-=p*.75f;
                    float seam=x+.19f*y;
                    if(Abs(y)>(compact?.44f:.33f))return 1;
                    if(Abs(seam+.22f)<(compact?.055f:.038f)||Abs(x-.18f-.21f*y)<.046f)return 0;
                    return x<-.20f||x>.20f&&(rare||y<.11f)||(y<-.09f&&x<.13f)?(byte)3:(byte)2;
                case 5: // Electrolytic blue side wall and one broad turning turquoise crescent.
                    x-=p*.75f;
                    float arm=.065f+(rare?.92f:1.27f)*y*y;
                    if(x<arm-.18f||x>arm+.19f)return x<-.27f?(byte)1:(byte)0;
                    if(x>arm-.04f&&x<arm+(compact?.12f:.066f))return 3;
                    return 2;
                case 6: // Opposed violet planes with a short iridescent center ridge.
                    x-=p*.52f;
                    float joint=y-.35f*x+(rare?.045f:-.015f);
                    if(Abs(x)<(compact?.23f:.18f)&&Abs(joint)<(compact?.13f:.09f))return 3;
                    if(x<-.04f&&joint>0||x>.04f&&joint<0)return 2;
                    return Abs(joint)<.31f?(byte)1:(byte)0;
                case 7: // Fixed titanium shell; tapering front face and cool reflecting shoulder.
                    if(x<-.34f||y<-.30f||y>.35f||x+.84f*Abs(y)>.52f)return 0;
                    if(x>.16f&&y>.025f)return 3;
                    if(x>.02f-.48f*y)return 2;
                    return x>-.26f?(byte)1:(byte)0;
                default:return 0;
            }
        }
    }
}
