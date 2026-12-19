using System;

namespace CsSkin.Core
{
    // Topographic graphics depict entirely fictional landscapes. Value planes
    // remain legible before hue is applied; small panels retain the main contour.
    internal static class StudioTopoR3
    {
        internal static readonly uint[][] Colors = {
            new uint[]{0x4F3D42,0x86655A,0x362C3A,0xEDBB83}, // crater
            new uint[]{0x314851,0x689296,0x344860,0xDBE6BC}, // twin peaks
            new uint[]{0x514050,0x896579,0x312D40,0xE6A88D}, // ravine
            new uint[]{0x2C5061,0x79A5AA,0x335577,0xDFEBDB}, // ice shelf
            new uint[]{0x3A544F,0x77A282,0x335867,0xD8DBA6}, // delta
            new uint[]{0x58423D,0x9D6D55,0x352C39,0xECBF87}, // rift
            new uint[]{0x3F4662,0x7777A0,0x313652,0xF0CBBF}, // eye
            new uint[]{0x3E4B50,0x728680,0x2A3944,0xE7D39A}  // interrupted map
        };
        // Annular, split, broad, diagonal, inset, split, annular, diagonal.
        internal static readonly int[] Layouts = {5,3,0,4,1,3,5,4};
        internal static bool Fixed(int n)=>n==0||n==7;
        private static float A(float x)=>Math.Abs(x);
        private static float S(float x)=>x*x;
        private static bool R(float x,float y,float l,float r,float b,float t)=>x>=l&&x<=r&&y>=b&&y<=t;
        internal static byte Sample(int n,float u,float v,float phase,bool rare,bool compact)
        {
            float x=u-.5f,y=v-.5f,w=compact?.15f:.105f;
            float p=Math.Max(-.24f,Math.Min(.24f,phase))*.46f;
            switch(n)
            {
                case 0: // Single offset impact ring and hollow; no second seed position.
                    float d=S((x+.07f)*1.21f)+S(y-.015f);
                    return d<.049f?(byte)2:d<.175f?(byte)3:d<.253f?(byte)1:(byte)0;
                case 1: // Separated peaks; the low central saddle must remain open.
                    x-=p;
                    float l=A(x+.28f)*1.32f+A(y+.09f)*.65f;
                    float r=A(x-.25f)*1.39f+A(y-.13f)*.63f;
                    if(l<(compact?.178f:.13f)||r<(compact?.172f:.126f))return 3;
                    if(x<-.12f&&l<.32f||x>.11f&&r<.32f)return rare&&y<-.15f?(byte)2:(byte)1;
                    return x<-.14f?(byte)2:(byte)0;
                case 2: // A deep, connected ravine, with one small survey bank.
                    float h=x<-.17f?-.24f:x<.14f?.055f:.27f;
                    h+=p;
                    if(compact&&R(x,y,-.13f,.13f,-.43f,-.245f))return 3;
                    if(A(y-h)<(compact?.113f:.092f))return 2;
                    if(A(y-h)<(compact?.24f:.17f))return 3;
                    return y>h||rare&&R(x,y,-.44f,-.22f,.17f,.42f)?(byte)1:(byte)0;
                case 3: // Flat-ended ice shelf, not a diagonal trough.
                    float cut=.10f-y*.38f+p;
                    if(x>cut)return 2;
                    if(cut-x<(compact?.23f:.15f))return 3;
                    if(y<-.22f||rare&&x<-.22f&&y>.17f)return 1;
                    return 0;
                case 4: // Forked delta; the splayed terminal turns down on rare plates.
                    y-=p;
                    float spread=Math.Max(0,x+.10f);
                    if(x<-.09f&&A(y+.06f)<w)return 3;
                    if(x>=-.10f&&(A(y-spread*.68f)<w||A(y+spread*(rare?1.02f:.69f))<w))return 3;
                    if(x>-.10f&&A(y)<spread)return 1;
                    return y<-.29f?(byte)2:(byte)0;
                case 5: // Two broad cut faces around a gap; rare plate adds a far ledge.
                    float g=x-(y>.12f?.13f:-.07f)-p;
                    if(A(g)<(compact?.122f:.082f))return 2;
                    if(A(g)<(compact?.27f:.187f))return 3;
                    return g<0||rare&&x>.22f&&y>.20f?(byte)1:(byte)0;
                case 6: // An interrupted asymmetric spiral and offset inner eye.
                    x-=p;
                    if(R(x,y,-.18f,.05f,-.17f,.08f))return 2;
                    float z=A(x+.04f)*1.08f+A(y+.015f);
                    if(z<.46f&&z>(compact?.18f:.229f)&&(x<.08f||y<-.10f||rare&&y>.235f))return 3;
                    return y>.17f&&x>.02f?(byte)1:(byte)0;
                case 7: // One diagonal cut truncates an orthogonal map with a lost corner.
                    if(x<-.08f+y*.57f||x>.19f&&y<-.19f)return 2;
                    if(A(y-.08f)<w||A(x-.24f)<w||!compact&&A(y+.24f)<.076f)return 3;
                    return x>.22f?(byte)1:(byte)0;
                default:return 0;
            }
        }
    }
}
