using System;

namespace CsSkin.Core
{
    // Four deliberate value planes: paper/sky, terrain, secondary silhouette, subject.
    internal static class StudioSceneR3
    {
        internal static readonly uint[][] Colors = {
            new uint[]{0x2B4056,0x66868B,0x302A43,0xF4BA75}, // Dock
            new uint[]{0x302943,0x735676,0x17182E,0xF6CF82}, // Eclipse
            new uint[]{0x273353,0x607BA1,0xAD89AD,0xFFF0B1}, // Night
            new uint[]{0x4A3658,0x7F627F,0x2D3858,0xF5AFB3}, // Whale
            new uint[]{0x223B51,0x4C7C83,0xDF9464,0xFFF0C8}, // Lighthouse
            new uint[]{0x294956,0x5B8B8A,0xE0A976,0xC6F2CB}, // Bottle
            new uint[]{0x3D3B60,0x6D6F9D,0xAF8FA8,0xFFE3B6}, // Drift
            new uint[]{0x30374B,0x758595,0x402E46,0xFFC26C}  // Train
        };
        internal static readonly int[] Layouts = {0,1,5,0,1,1,0,1};
        internal static bool Fixed(int n) => n==1||n==4;
        private static float Abs(float n)=>Math.Abs(n);
        private static float Sq(float n)=>n*n;
        private static bool Rect(float x,float y,float a,float b,float c,float d)=>x>=a&&x<=b&&y>=c&&y<=d;
        internal static byte Sample(int n,float u,float v,float phase,bool rare,bool compact)
        {
            float x=u-.5f,y=v-.5f;
            switch(n)
            {
                case 0: // A crane, lamp and stepped dock against water; rare twin mooring lamp.
                    x-=phase*.48f;
                    if(compact)
                    {
                        if(Rect(x,y,-.32f,-.10f,-.23f,.39f)||Rect(x,y,-.31f,.36f,.06f,.38f))return 3;
                        if(y<-.20f)return x>-.34f&&x<.43f?(byte)2:(byte)1;
                        return rare&&Rect(x,y,.17f,.37f,-.08f,.15f)?(byte)3:(byte)0;
                    }
                    if(Rect(x,y,-.23f,-.10f,-.23f,.34f)||Rect(x,y,-.22f,.21f,.18f,.32f)
                       ||Rect(x,y,.13f,.24f,.02f,.22f)||rare&&Rect(x,y,.27f,.36f,.03f,.14f))return 3;
                    if(y<-.20f)return y<-.32f&&Abs(x)>.28f?(byte)1:(byte)2;
                    return 0;
                case 1: // Fixed gold annulus, asymmetric inner shadow, distant ground.
                    float r=Sq(x*1.22f)+Sq(y+.015f);
                    if(r<.178f)return Sq((x+.035f)*1.25f)+Sq(y-.018f)<(compact?.047f:.078f)?(byte)2:(byte)3;
                    return y<-.24f&&Abs(x)>.29f?(byte)1:(byte)0;
                case 2: // Cross-shaped star with broad arc, bright compact silhouette.
                    x-=phase*.55f;y-=rare?.075f:0;
                    if((Abs(x)<.103f&&Abs(y)<.36f)||(Abs(y)<.115f&&Abs(x)<.31f))return 3;
                    return Abs(y-(-.23f+.42f*x+.44f*x*x))<.10f&&x<.24f?(byte)1:(byte)0;
                case 3: // Whale's continuous body, forked tail, contrasting water band.
                    x-=phase*.28f;
                    if(compact)
                    {
                        // Tile the visual around a single fork rising from the water:
                        // diagonal tips, negative middle channel and one vertical stem.
                        float ay=Abs(x);
                        if(y>-.11f&&y<.38f&&ay>.074f+Math.Max(0,y)*.34f
                            &&ay<.43f&&Abs(y-(.005f+.62f*ay))<.20f)return 3;
                        if(y<.16f&&y>-.37f&&ay<.13f+Math.Max(0,y)*.62f)return 3;
                        return y<-.27f&&ay>.12f?(byte)2:(byte)0;
                    }
                    if(Sq((x+.074f)*3.02f)+Sq((y+.028f)*5.14f)<1||
                       (x>.12f&&x<.41f&&Abs(y-.67f*(x-.15f))<(compact?.16f:.10f))||
                       (x>.26f&&x<.44f&&Abs(y-.25f)<(rare?.17f:.13f)))return 3;
                    if(!compact&&x<-.10f&&x>-.18f&&y>.16f&&y<.35f)return 1;
                    return y<-.23f?(byte)2:(byte)0;
                case 4: // Fixed lighthouse, dark crown, warm lantern and one directed beam.
                    if(Rect(x,y,-.22f,-.02f,-.31f,.17f)||Rect(x,y,-.27f,.025f,.08f,.24f))return 3;
                    if(Rect(x,y,-.28f,.03f,.24f,.35f))return 2;
                    if(x>.02f&&x<.44f&&Abs(y-.16f)<.04f+.22f*x)return 2;
                    return y<-.30f?(byte)1:(byte)0;
                case 5: // Floating bottle has a shoulder and stopped neck, not an oval gem.
                    x-=phase*.48f;y-=x*(rare?.43f:.20f);
                    if(Rect(x,y,-.37f,.12f,-.23f,.18f)||x>.10f&&x<.25f&&Abs(y)<.15f-(x-.10f)*.35f)
                        return !compact&&Rect(x,y,-.24f,-.075f,-.12f,.095f)?(byte)2:(byte)3;
                    if(Rect(x,y,.24f,.40f,-.09f,.09f))return 2;
                    return Abs(y+.32f+.07f*x)<.10f?(byte)1:(byte)0;
                case 6: // Stratospheric capsule plus a single asymmetric tether.
                    x-=phase*.40f;
                    if(Abs(x-.09f)*1.95f+Abs(y-.12f-.38f*x)<(compact?.40f:.35f))return 3;
                    return Abs(y-(-.24f-.34f*x+1.55f*x*x))<(compact?.14f:.10f)&&x<.22f?(byte)(rare?2:1):(byte)0;
                case 7: // Train: two dark windows, staggered nose, far track. Rare longer cabin.
                    x-=phase*.25f;
                    if(compact)
                    {
                        // Front lantern pair framing a cold windshield rather than
                        // a single broad orange stripe on a 2–4 px tall plate.
                        float ax=Abs(x);
                        if(y<.045f&&y>-.36f&&ax<.41f&&ax>.12f)return 3;
                        if(y>=-.12f&&y<.27f&&ax<.29f)return 2;
                        if(y>=.20f&&y<.35f&&ax<.30f)return 1;
                        return 0;
                    }
                    if((Rect(x,y,-.43f,.30f,-.21f,.21f)||Rect(x,y,.24f,.45f,-.22f,.02f)))
                    {
                        if(Rect(x,y,.06f,.24f,-.012f,.20f)||(!compact||rare)&&Rect(x,y,-.21f,-.035f,-.012f,.20f))return 2;
                        return 3;
                    }
                    return Abs(y+.33f)<.10f?(byte)1:(byte)0;
                default:return 0;
            }
        }
    }
}
