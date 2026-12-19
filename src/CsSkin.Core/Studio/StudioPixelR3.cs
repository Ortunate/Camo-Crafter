using System;

namespace CsSkin.Core
{
    // Four value planes: field, large structure, motif shadow, motif light.
    internal static class StudioPixelR3
    {
        internal static readonly uint[][] Colors = {
            new uint[]{0x332C38,0x634650,0xA65B50,0xF7A066}, // Cinder
            new uint[]{0x34483E,0x697A55,0x273D33,0xC4C779}, // Moss
            new uint[]{0x574738,0x8D6951,0x352E33,0xF3CE81}, // Drift
            new uint[]{0x404953,0x71868E,0x303B4E,0xDDF0E4}, // Fog
            new uint[]{0x465851,0x687B67,0x273B37,0xD2DCA4}, // Lichen
            new uint[]{0x304D66,0x50818B,0x233444,0xA0E1D2}, // Tide
            new uint[]{0x57383E,0xA05D52,0x362932,0xE4AE87}, // Brick
            new uint[]{0x445060,0x8A9697,0x263442,0xE1E3CF}  // Ash
        };
        internal static readonly int[] Layouts = {1,0,4,1,5,0,3,1};
        internal static bool Fixed(int n) => n==2||n==7;
        private static float Abs(float x)=>Math.Abs(x);
        private static bool Rect(float x,float y,float a,float b,float c,float d)=>
            x>=a&&x<=b&&y>=c&&y<=d;
        private static int Grid(float x,int n)=>(int)Math.Floor((x+.5f)*n);
        private static int Parity(int x)=>x&1;

        internal static byte Sample(int n,float u,float v,float phase,bool rare,bool compact)
        {
            float x=u-.5f,y=v-.5f;
            phase=Math.Max(-.25f,Math.Min(.25f,phase));
            switch(n)
            {
                case 0: // Hot islands, not a noisy field; rare third coal.
                    x-=phase*.48f;
                    if(rare&&Rect(x,y,-.12f,.09f,-.43f,-.22f))return 3;
                    if(Rect(x,y,-.36f,-.13f,-.21f,.15f)||
                       (rare||!compact)&&Rect(x,y,.19f,.36f,.12f,.33f))return 3;
                    if(Rect(x,y,-.43f,-.07f,-.30f,.22f)||
                       (!compact||rare)&&Rect(x,y,.13f,.42f,.04f,.39f))return 2;
                    return x<.15f&&y<-.11f?(byte)1:(byte)0;
                case 1: // A contiguous bloom advancing from the inner edge.
                    float front=y<-.16f?-.13f:y<.08f?.22f:y<.30f?.08f:-.06f;
                    front+=phase*.48f+(rare&&y<.08f&&y>-.16f?.10f:0);
                    if(x<front-.17f)return x<front-.36f&&y<-.09f?(byte)2:(byte)1;
                    return x<front?(byte)3:(byte)0;
                case 2: // Unbroken dune crest; one-sided taper, not a repeated wave.
                    float ridge=x<-.16f?-.08f:x<.16f?.04f:.19f;
                    if(Abs(y-ridge)<(compact?.13f:.096f))return 3;
                    if(y<ridge)return x<.16f&&y>ridge-.31f?(byte)1:(byte)2;
                    return 0;
                case 3: // Telegraph columns: quiet marks with one bright stop.
                    x-=phase*.42f;
                    if(Rect(x,y,.13f,.35f,-.12f,.33f))return 3;
                    if(Rect(x,y,-.37f,-.19f,-.34f,.05f)||
                        !compact&&Rect(x,y,-.11f,.07f,-.18f,.22f))return 1;
                    return rare&&Rect(x,y,.07f,.40f,-.42f,-.21f)?(byte)2:(byte)0;
                case 4: // One open ring and an optional secondary growth.
                    x-=phase*.50f;
                    float t=Abs(x+.05f)*1.12f+Abs(y+.02f);
                    if(t<(compact?.19f:.20f))return 2;
                    if(t<.42f&&(x<.16f||Abs(y)>.095f))return 3;
                    if(rare&&Rect(x,y,.28f,.47f,.16f,.41f))return 3;
                    return rare&&!compact&&x>.27f&&y>.13f?(byte)1:(byte)0;
                case 5: // Two shelves with a trough; a rare deep offshore shelf.
                    x-=phase*.44f;
                    float crest=x<-.30f?-.25f:x<-.10f?.17f:x<.12f?-.13f:x<.32f?.27f:.01f;
                    if(Abs(y-crest)<(compact?.15f:.104f))return 3;
                    if(rare&&Rect(x,y,.30f,.47f,-.11f,.21f))return 1;
                    if(y<crest)return y<-.27f+(rare?.085f:0)?(byte)2:(byte)1;
                    return 0;
                case 6: // Running bond with a deliberately chipped corner.
                    int row=Grid(y,compact?2:3);
                    int q=Grid(x+phase*.38f+Parity(row)*.14f,10);
                    if(rare&&Rect(x,y,-.49f,-.28f,.19f,.43f))return 3;
                    if(q%3==0||Abs((y+.5f)*(compact?2:3)-row)<.12f)return 2;
                    if(Rect(x,y,.03f,.18f,-.19f,.02f))return 0;
                    return Parity(q+row)==1||rare&&x>.19f?(byte)3:(byte)1;
                case 7: // Inverted chalk field surrounding one dark knockout stair.
                    float top=x<-.13f?-.05f:x<.09f?.13f:.26f;
                    if(Rect(x,y,-.34f,.34f,-.25f,top))return 2;
                    return y<-.31f||x>.39f?(byte)1:(byte)3;
                default:return 0;
            }
        }
    }
}
