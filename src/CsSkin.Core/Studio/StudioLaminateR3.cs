using System;

namespace CsSkin.Core
{
    // Painted plane, middle ply, visible ply edge, and focal bright veneer.
    internal static class StudioLaminateR3
    {
        internal static readonly uint[][] Colors = {
            new uint[]{0x43263E,0x814865,0xD58C9E,0xF7CAB5}, // Onion
            new uint[]{0x293C35,0x596247,0xA68759,0xE1BD82}, // Tidewood
            new uint[]{0x493426,0x906242,0xB88958,0xE8C192}, // Chipboard
            new uint[]{0x272637,0x514A65,0x91829F,0xD7BED9}, // Vinyl
            new uint[]{0x363A47,0x646D79,0xA79891,0xE2C6A8}, // Fault
            new uint[]{0x283D4C,0x426578,0x77ABBC,0xCEE5D9}, // Spar
            new uint[]{0x583347,0x9C516B,0xE48F9E,0xFFD3BF}, // Candy
            new uint[]{0x423725,0x78603B,0xB79957,0xE8CD97} // Rings
        };
        internal static readonly int[] Layouts = {1,0,0,1,4,0,3,2};
        internal static bool Fixed(int n) => n == 3 || n == 6;
        private static float A(float f) => Math.Abs(f);
        private static bool Chip(float x,float y,float cx,float cy,float width,float height,float lean)
        {
            float dx=x-cx, dy=y-cy;
            return A(dx)<width && A(dy-lean*dx)<height*(1-.60f*A(dx)/width);
        }

        internal static byte Sample(int n,float u,float v,float phase,bool rare,bool compact)
        {
            float x=u-.5f,y=v-.5f;
            float p=Fixed(n)?0:Math.Max(-.12f,Math.Min(.12f,phase));
            switch(n)
            {
                case 0: // Onion: elliptical, nested rose-tinted slices with an offset dark heart.
                    float dx=x+.10f-p, dy=y+.06f*(rare?1:-1);
                    float r=dx*dx*1.35f+dy*dy*.63f;
                    if(r<.024f)return dy>.025f?(byte)1:(byte)0;
                    if(r<(compact?.090f:.069f))return dx+.35f*dy<.09f?(byte)3:(byte)2;
                    if(r<.149f)return 1;
                    return !compact&&r<.177f&&dx<0?(byte)2:(byte)0;
                case 1: // Tidewood: a rear knot interrupts two long swept grain bands.
                    float k=x-.17f-p;
                    float grain=y-.11f*(float)Math.Sin(6f*(x-p));
                    float knot=k*k+.56f*grain*grain;
                    if(knot<.022f)return 0;
                    if(knot<(compact?.090f:.053f))return grain>-.14f?(byte)3:(byte)2;
                    if(A(grain-.22f)<.087f+.12f*(x+.5f))return 2;
                    return grain<-.12f&&(rare||x<.29f)?(byte)1:(byte)0;
                case 2: // Chipboard: irregular suspended flakes, not repeated confetti.
                    if(Chip(x,y,-.24f+p,-.13f,.22f,compact?.16f:.106f,.44f))return 2;
                    if(Chip(x,y,.19f+p*.5f,.16f,.24f,compact?.18f:.105f,-.49f))return 3;
                    if(Chip(x,y,.28f-p,-.24f,.17f,.10f,rare?.67f:.22f))return 2;
                    return y<-.30f||y>.38f?(byte)1:(byte)0;
                case 3: // Vinyl: fixed dark groove, paired lead-ins, charcoal shoulders.
                    float groove=y+.16f*x+.18f*x*x;
                    if(A(groove)<(compact?.15f:.13f)) return 0;
                    if(groove>.13f&&groove<.27f)return 3;
                    if(groove<-.13f&&groove>-.28f)return 2;
                    return 1;
                case 4: // Fault: ocher strata kicked upward at one diagonal fracture.
                    float fault=x+.32f*y-p;
                    if(A(fault)<(compact?.056f:.039f))return 0;
                    float bed=y+(fault>0?(rare?.36f:.27f):0)+.13f*x;
                    if(A(bed-.08f)<(compact?.16f:.102f))return fault>.01f?(byte)3:(byte)2;
                    return bed<-.13f||bed>.30f?(byte)1:(byte)0;
                case 5: // Spar: two widening ribs, forked end and dark channel.
                    float along=x+.5f;
                    float rib=.09f+(.31f+p)*along;
                    if(A(A(y)-rib)<(compact?.117f:.080f))return y>0?(byte)3:(byte)2;
                    if(rare&&x>.22f&&A(y)<.11f)return 2;
                    return A(y)<rib?(byte)0:(byte)1;
                case 6: // Candy: fixed cut ends on two split islands, sugar-pink laminated faces.
                    float lip=A(x)+.18f*y;
                    if(lip>.35f)return A(y)<.28f?(byte)3:(byte)2;
                    if(lip>.22f)return y>.15f?(byte)1:(byte)2;
                    return 0;
                case 7: // Rings: off-canvas heartwood leaves cropped amber arcs.
                    float rx=x+.56f-p, ry=y+.27f+(rare?.13f:0);
                    float arc=rx*rx+.72f*ry*ry;
                    if(arc<.14f)return 1;
                    if(arc<(compact?.36f:.29f))return 3;
                    if(arc<.46f)return 0;
                    return arc<.73f?(byte)2:(byte)1;
                default: return 0;
            }
        }
    }
}
