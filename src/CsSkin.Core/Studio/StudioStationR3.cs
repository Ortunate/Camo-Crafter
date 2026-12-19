using System;

namespace CsSkin.Core
{
    internal static class StudioStationR3
    {
        // Dark shell, quiet panel, inset mark and primary ink.
        internal static readonly uint[][] Colors = {
            new uint[]{0x343B48,0x6E656F,0x993D48,0xF77666},
            new uint[]{0x333A3A,0x586760,0x887B4C,0xF1C957},
            new uint[]{0x303D50,0x526578,0x3A829D,0x7FE0E6},
            new uint[]{0x364343,0x566559,0x728855,0xCCDD80},
            new uint[]{0x3D394E,0x62516F,0x8C5294,0xDEA3D2},
            new uint[]{0x41383C,0x68514D,0xA9624C,0xF6A169},
            new uint[]{0x333D54,0x566681,0x949680,0xE8DDA7},
            new uint[]{0x2D424C,0x4C666D,0x538A85,0xA4E5CB}
        };
        internal static readonly int[] Layouts={1,1,1,1,1,1,1,1};
        internal static bool Fixed(int n)=>n!=2&&n!=5;
        private static float Abs(float a)=>Math.Abs(a);
        private static float Sq(float a)=>a*a;
        // Normalized panel coordinates; layout preserves a visual hierarchy at narrow sprite size.
        private static bool Rect(float x,float y,float l,float r,float t,float b)=>
            x>=l&&x<=r&&y>=t&&y<=b;
        internal static byte Sample(int n,float u,float v,float phase,bool rare,bool compact)
        {
            float x=u-.5f,y=v-.5f;
            switch(n)
            {
                case 0: // Twin-width beacon post: primary stem terminates in a cross cap.
                    if(Rect(x,y,-.38f,.26f,-.12f,.12f)||Rect(x,y,.14f,.28f,-.32f,.32f))return 3;
                    return Rect(x,y,-.41f,.33f,-.21f,.21f)?(byte)2:(byte)0;
                case 1: // Two asymmetrical ranks interrupted by one triangular bite.
                    if(Rect(x,y,-.28f,-.06f,-.34f,.34f)&&!(y<-.12f&&x>-.22f-y*.33f))return 3;
                    if(Rect(x,y,.12f,.26f,-.25f,.25f))return 3;
                    return Rect(x,y,-.36f,.34f,-.40f,.40f)?(byte)1:(byte)0;
                case 2: // Sonar sweep keeps the opening; rare state adds a second return.
                    y-=phase*.19f;
                    float ring=Sq(x*1.4f+.12f)+y*y;
                    if(x<.08f&&ring<(compact?.170f:.145f)&&ring>(compact?.043f:.070f))return 3;
                    if(Rect(x,y,.15f,.33f,-.14f,.06f)||rare&&Rect(x,y,.23f,.37f,.17f,.28f))return 3;
                    return ring<.180f?(byte)1:(byte)0;
                case 3: // Opposed airlock brackets set around a pronounced central void.
                    if((Abs(x+.29f)<.065f||Abs(x-.29f)<.065f)&&Abs(y)<.30f)return 3;
                    if(Abs(Abs(y)-.26f)<.072f&&Abs(x)>.15f&&Abs(x)<.35f)return 3;
                    return Rect(x,y,-.15f,.15f,-.16f,.16f)?(byte)1:(byte)0;
                case 4: // One offset transfer route with discrete square terminals.
                    if(Rect(x,y,-.36f,-.18f,.09f,.33f)||Rect(x,y,.18f,.36f,-.32f,-.08f))return 3;
                    float elbow=x<-.095f?.21f:x>.095f?-.20f:-x*2.15f;
                    if(Abs(x)<.24f&&Abs(y-elbow)<(compact?.14f:.086f))return 2;
                    return Rect(x,y,-.40f,.40f,-.37f,.37f)?(byte)1:(byte)0;
                case 5: // Horizontal cargo arrow, visibly separated from the independent receiving block.
                    x-=phase*.17f;
                    if(Rect(x,y,.23f,.40f,-.28f,.28f))return 2;
                    if(Rect(x,y,-.40f,-.29f,-.085f,.085f)||
                        Rect(x,y,-.23f,.01f,-.085f,.085f)||
                        (x>-.04f&&x<.15f&&Abs(y)<(.15f-x)*1.33f))return 3;
                    return rare&&Rect(x,y,-.27f,.16f,.24f,.31f)?(byte)2:(byte)0;
                case 6: // Long-short dotted footpath linked by an independently weighted square marker.
                    if(Rect(x,y,-.38f,-.08f,.18f,.33f)||Rect(x,y,-.025f,.11f,-.15f,.17f)||
                        Rect(x,y,.19f,.34f,-.24f,-.10f))return 3;
                    return Rect(x,y,-.43f,.38f,-.29f,.39f)&&Abs(y+.53f*x)<.19f?(byte)1:(byte)0;
                case 7: // Cold bay: broad C-frame, interior has an explicit quiet field.
                    if(Abs(y)<.15f&&Abs(x)<.22f)return 0;
                    if(Rect(x,y,-.35f,-.21f,-.34f,.34f)||Rect(x,y,-.35f,.32f,-.36f,-.20f)
                        ||Rect(x,y,-.35f,.32f,.20f,.36f)||Rect(x,y,.21f,.34f,-.36f,-.10f)
                        ||Rect(x,y,.21f,.34f,.10f,.36f))return 3;
                    return Rect(x,y,-.40f,.38f,-.40f,.40f)?(byte)1:(byte)0;
                default:return 0;
            }
        }
    }
}
