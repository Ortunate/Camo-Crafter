using System;

namespace CsSkin.Core
{
    // Four pigments per panel: base, trim, shadow and late-wearing highlight.
    internal static class StudioTradeR3
    {
        internal static readonly int[] Layouts={0,4,1,3,5,4,0,3,5,4,0,3,1,5,0,3};
        internal static readonly uint[][] Colors={
            new uint[]{0x413940,0x956958,0x1D2029,0xFFAE50},
            new uint[]{0x2E3F54,0x73969C,0x25303C,0xFFAF70},
            new uint[]{0x293845,0x557895,0x182836,0x92ECF0},
            new uint[]{0x563A39,0x925449,0x442C33,0xF8C792},
            new uint[]{0x2A4247,0x728896,0x1A2D38,0xD1F782},
            new uint[]{0x304258,0x859BBF,0x253045,0xF6EDD8},
            new uint[]{0x453752,0x9664A4,0x302843,0xDFCAF8},
            new uint[]{0x493A34,0x926931,0x312534,0xFFCC58},
            new uint[]{0x155161,0x55ABA6,0x21394D,0xEDFBB0},
            new uint[]{0x683543,0xCC6248,0x412B36,0xFFE0A0},
            new uint[]{0x244341,0x6C9B67,0x183336,0xE2E573},
            new uint[]{0x633E40,0xC16C50,0x492E3B,0xF4C79A},
            new uint[]{0x272837,0x677585,0x141727,0xFF8175},
            new uint[]{0x663757,0xC06A97,0x422546,0xFFE1C8},
            new uint[]{0x346B97,0x83C7D5,0xDE6254,0xFFE550},
            new uint[]{0xD19563,0x954737,0x4B3243,0xFFF0AC}
        };
        private static float Cycle(float x)=>x-(float)Math.Floor(x);
        private static float Sq(float x)=>x*x;
        internal static byte Sample(int k,float u,float v,float phase,bool rare,bool narrow)
        {
            float x=u-.5f,y=v-.5f;
            float a=u+phase*.18f;
            float b=Cycle(a*(narrow?3:5));
            float h=Math.Abs(y);
            switch(k)
            {
                case 0: // Hot plates with staggered expansion seams.
                    float joint=Cycle(a*(rare?4:3)+(y>0?.15f:0));
                    return (byte)(joint<.12f?2:joint>.57f&&joint<.87f&&h<.3f?3:1);
                case 1: // Cable loom with crimped collars.
                    float path=Math.Abs(h-.18f-.08f*(float)Math.Sin(a*11));
                    return (byte)(b<.21f?3:path<.10f?1:path<.18f?2:rare?1:0);
                case 2: // Louvres above and below a cold spine.
                    float fin=Cycle(a*(rare?6:8)+h*.49f);
                    return (byte)(h<.11f?3:fin<.40f?1:fin<.62f?2:0);
                case 3: // Scalloped weld with alternating heat shadows.
                    float lip=Math.Abs(y-.1f*(float)Math.Cos(a*8));
                    return (byte)(lip<.16f&&Cycle(b+lip*2)<(rare?.88f:.63f)?3:lip<.31f?1:2);
                case 4: // Pairs of illuminated port holes.
                    return (byte)(h>.31f?1:b<.12f?0:h<.2f&&(rare||b>.41f)?3:2);
                case 5: // Pleated sails, alternating fold directions.
                    float fold=Cycle(a*3+v*.39f);
                    return (byte)(fold<v*.65f?3:fold<(rare?.85f:.63f)?1:2);
                case 6: // Canted orbit and moving satellite.
                    float ring=Sq(x*2.36f)+Sq((y+x*.45f)*3.7f);
                    return (byte)(Math.Abs(ring-1)<(narrow?.65f:.33f)?3:Math.Abs(x-phase*.54f)<.09f&&h<.19f?3:rare?1:0);
                case 7: // Offset hexagonal cells.
                    float cell=Math.Abs(Cycle(a*4+(y<0?.5f:0))-.5f);
                    float hex=Math.Max(cell*2,cell+Math.Abs(h-.25f)*4);
                    return (byte)(hex>.82f?2:hex<(rare?.72f:.51f)?3:1);
                case 8: // Curved soda label with bubbles.
                    float wave=.23f*(float)Math.Sin(a*8);
                    return (byte)(Math.Abs(y-wave)<.14f?3:Sq(b-.4f)+Sq(h-.33f)<.027f?3:y<wave?1:rare?2:0);
                case 9: // Apron pocket, piping and bib ties.
                    float pocket=Math.Max(Math.Abs(x-phase*.26f)*1.55f,Math.Abs(y-.11f));
                    return (byte)(Math.Abs(pocket-.32f)<.064f||Math.Abs(h-u*.3f)<.05f?3:pocket<.32f?1:rare?2:0);
                case 10: // Alternating almond leaves along a stem.
                    float stem=y-.09f*(float)Math.Sin(a*9);
                    float leaf=Math.Abs(stem-(b-.5f)*.73f)+Math.Abs(b-.5f)*.4f;
                    return (byte)(Math.Abs(stem)<.066f?3:leaf<.23f?b>.5f||rare?3:1:0);
                case 11: // Gingham check.
                    return (byte)((b<.5f?1:0)+(Cycle(v*(rare?3:2))<.5f?2:0));
                case 12: // Record grooves and paper label.
                    float r=Sq((x-.09f*phase)*1.75f)+Sq(y);
                    return (byte)(r<(rare?.08f:.04f)?3:r>.26f?0:Cycle(r*18)<.4f?1:2);
                case 13: // Opposed saddle stitches.
                    return (byte)(Math.Abs(h-.23f)<.11f&&Cycle(b+y*.52f)<(rare?.8f:.62f)?3:h<.09f?2:0);
                case 14: // Four fixed curved vanes.
                    if(Math.Abs(x)+h<.17f)return 3;
                    if(x*x+y*y>.27f)return 0;
                    return ((x*y>0)==(Math.Abs(x)>.44f*h))?(byte)2:(byte)3;
                default: // Ticket punches with a perforated stub.
                    return (byte)(Math.Abs(u-.73f)<.04f&&Cycle(v*3)<.6f?2:u>.73f?1:
                        h<(rare?.31f:.21f)&&b<.43f?3:h>.38f?2:0);
            }
        }
    }
}
