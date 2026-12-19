using System;

namespace CsSkin.Core
{
    internal static class StudioInlayR3
    {
        // Dark binder, enamel field, narrow inlay seam, polished focal piece.
        internal static readonly uint[][] Colors = {
            new uint[]{0x213D48,0x337E7E,0x8E8455,0xD9C782},
            new uint[]{0x2C4852,0x527F7F,0x82AD9F,0xCEDCC0},
            new uint[]{0x2D393E,0x536359,0xA68557,0xD9B472},
            new uint[]{0x453946,0x79697A,0x9F7C78,0xCBA993},
            new uint[]{0x383341,0x895A49,0xBD8859,0xF2C17E},
            new uint[]{0x38444E,0x667983,0x9DA4A0,0xDFD4BF},
            new uint[]{0x304841,0x617B55,0x997F56,0xD9BB81},
            new uint[]{0x343B4C,0x62647C,0x926976,0xE6AC63}
        };
        internal static readonly int[] Layouts={1,4,0,3,5,3,1,4};
        internal static bool Fixed(int n)=>n!=1&&n!=4&&n!=5;
        private static float A(float a)=>Math.Abs(a);
        private static float Q(float a)=>a*a;
        private static bool Rect(float x,float y,float l,float r,float t,float b)=>
            x>=l&&x<=r&&y>=t&&y<=b;
        private static bool Ring(float x,float y,float r,float w)=>A(Q(x)+Q(y)-Q(r))<w;

        internal static byte Sample(int n,float u,float v,float phase,bool rare,bool compact)
        {
            float x=u-.5f,y=v-.5f;
            switch(n)
            {
                case 0: // Lobed eye: a shallow pointed rim around an off-center dark pupil.
                    float eye=A(y+.07f)+Q(x*1.56f+.13f)*.64f;
                    if(Q((x+.10f)*1.8f)+Q(y+.07f)<.030f)return 0;
                    if(eye<(compact?.205f:.165f))return 3;
                    if(eye<.246f)return 2;
                    return eye<.33f?(byte)1:(byte)0;
                case 1: // Three beach shards have independent slopes with dark grout between.
                    float cut=y-(x+phase*.125f)*.72f;
                    if(cut>.065f&&x<.08f&&x>-.43f&&y<.35f)return 3;
                    if(cut<-.070f&&x>-.35f&&x<.36f&&y>-.36f)return 2;
                    if(x>.15f&&y>.10f&&x+y<.66f)return rare?(byte)3:(byte)1;
                    return A(cut)<.09f?(byte)0:(byte)1;
                case 2: // Gold bough: main stem bends upward and keeps two diverging tips.
                    float stem=.16f-.57f*x+.49f*Q(x);
                    if(A(x)<.42f&&A(y-stem)<(compact?.11f:.065f))return 3;
                    if(x>.0f&&x<.38f&&A(y-.62f*x+.085f)<(compact?.09f:.052f))return 2;
                    if(x>-.25f&&x<.015f&&A(y+.94f*x+.29f)<.060f)return 2;
                    return A(y-stem)<.25f?(byte)1:(byte)0;
                case 3: // A jagged gap removes one square from an old rotated board.
                    float a=x+y,b=x-y;
                    if(A(a)>.53f||A(b)>.54f||a>.15f&&b<-.12f)return 0;
                    if(A(a)<.061f||A(b)<.061f)return 1;
                    return a*b>0?(byte)3:(byte)2;
                case 4: // Corona rises from the lower-left; several rays survive around its disc.
                    float cx=x+.27f+phase*.105f,cy=y-.23f;
                    float r=Q(cx)+Q(cy);
                    if(r<.041f)return 0;
                    if(r<.103f||Ring(cx,cy,.36f,compact?.042f:.027f))return 3;
                    if(cy<.03f&&r<.28f&&
                       (A(cx+cy)<.078f||A(cx)<.077f||A(cx-cy)<.076f))return 2;
                    return rare&&r<.30f?(byte)1:(byte)0;
                case 5: // Three unequal pearls on a quiet diagonal cord.
                    float chord=y-.34f*x-phase*.10f;
                    if(Q(x+.28f)+Q(chord)<.015f||
                       Q(x+.015f)+Q(chord)<.035f||
                       Q(x-.29f)+Q(chord)<(compact?.019f:.015f))return 3;
                    if(A(chord)<.115f&&A(x)<.44f)return 2;
                    if(rare&&A(chord-.23f)<.060f&&A(x)<.27f)return 1;
                    return 0;
                case 6: // An asymmetric shield is nested with a small gold arrowhead.
                    float height=y+.02f,left=x+.15f;
                    float border=.25f-Math.Max(0,height)*.48f;
                    if(height<-.29f||height>.37f||A(left)>border)return 0;
                    if(height<-.19f||A(left)>border-(compact?.090f:.068f))return 3;
                    if(height>-.05f&&height<.19f&&A(left-height*.20f)<.073f)return 2;
                    return 1;
                case 7: // Unequal leaded panes surround a bright window low and right.
                    if(compact)
                    {
                        // One wide pane plus a true upright mullion. The first pass
                        // scattered the shine into a narrow strip on compact plates.
                        if(Rect(x,y,.11f,.40f,-.22f,.31f))return 3;
                        if(Rect(x,y,-.22f,.035f,-.25f,.28f))return 2;
                        return x<-.24f?(byte)1:(byte)0;
                    }
                    if(Rect(x,y,.03f,.41f,.08f,.34f))return 3;
                    if(A(x+.04f)<.062f||A(y-.01f)<.062f)return 0;
                    if(Rect(x,y,-.36f,-.09f,-.31f,.34f))return 1;
                    if(Rect(x,y,.03f,.40f,-.32f,-.06f))return 2;
                    return 0;
                default:return 0;
            }
        }
    }
}
