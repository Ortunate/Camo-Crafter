using System;

namespace CsSkin.Core
{
    /// <summary>R3 original stencil masters, normalized in a reviewed paint panel rather than whole object UV.</summary>
    internal static class StudioDarkStencil
    {
        internal readonly struct Ink
        {
            internal readonly uint Body, Rim, Cut, Mark;
            internal readonly byte Layout;
            internal Ink(uint body,uint rim,uint cut,uint mark,byte layout)
            { Body=body;Rim=rim;Cut=cut;Mark=mark;Layout=layout; }
        }

        internal static readonly Ink[] Finishes = {
            new Ink(0x2C4147,0x4F686A,0x13292C,0xE5BC75,1), // Harbor Hook: oxidized harbor sign on steel.
            new Ink(0x2E3946,0x556A77,0x192430,0xC8DFD1,3), // Broken Span: banks, dark break, light truss.
            new Ink(0x263A4E,0x456778,0x111F2D,0xD2EECC,1), // Oxygen Valve: offset mint stencil.
            new Ink(0x54483C,0x967953,0x261D1F,0xF7D899,1), // Blind Port: keyhole stop in warm alloy.
            new Ink(0x343044,0x645379,0x1A1928,0xEBD8C9,1), // Moon Stencil: silver crescent on dull purple.
            new Ink(0x484635,0x706A43,0x262D23,0xE8D698,3), // Missing Piece: single cut tab silhouette.
            new Ink(0x29433A,0x4E6956,0x152D29,0xD5DBA4,2), // Rivet Rows: staggered double punch.
            new Ink(0x40303A,0x74505F,0x231B29,0xFFBF94,1), // Departure: lead arrow and fading wake.
        };

        private static bool Box(float x,float y,float x0,float x1,float y0,float y1)=>
            x>=x0&&x<=x1&&y>=y0&&y<=y1;
        private static float Abs(float x)=>Math.Abs(x);
        private static float Sq(float x)=>x*x;

        // 0 body, 1 dark pressure relief, 2 metallic accent, 3 dominant stencil.
        // Template phase affects repeated placements or motif proportions, never the RGB.
        internal static byte Sample(int index,float u,float v,float phase,bool special,bool narrow)
        {
            float x=u-.5f,y=v-.5f;
            switch(index)
            {
                case 0: // Eye, upright shaft, curling toe, open inner hook.
                    x-=phase*.15f;
                    if(narrow)
                    {
                        if(Box(x,y,-.27f,-.08f,-.25f,.28f)||Box(x,y,-.19f,.25f,-.39f,-.15f)
                           ||Box(x,y,.11f,.31f,-.32f,-.045f))return 3;
                        return special&&Box(x,y,.17f,.34f,.17f,.35f)?(byte)2:(byte)0;
                    }
                    if(Sq(x+.12f)+Sq(y+.30f)<.026f)return 2;
                    if(Box(x,y,-.21f,-.05f,-.20f,.14f))return 3;
                    float c=Sq(x-.02f)+Sq(y-.13f);
                    if(y>.05f&&c<.086f)
                        return c>(narrow?.022f:.033f)?(byte)3:(byte)1;
                    return special&&Box(x,y,.20f,.31f,.04f,.17f)?(byte)2:(byte)0;
                case 1: // Unequal bridge halves broken by a broad angular loss.
                    float gap=(special?.15f:.10f)+.07f*y;
                    if(Abs(x-phase*.15f)<gap)return 1;
                    if(Abs(y+.08f)<.12f&&Abs(x)<.45f)return 3;
                    if(!narrow&&Abs(y+Abs(x-.27f)*.60f-.20f)<.09f&&x>.17f)return 2;
                    return !narrow&&Abs(y+Abs(x+.30f)*.6f-.19f)<.09f&&x<-.15f?(byte)2:(byte)0;
                case 2: // Radial valve with negative center. Narrow mode has two wide spokes.
                    float o=Sq(x)+Sq(y);
                    if(o<(narrow?.018f:.028f))return 1;
                    if(o>.132f&&o<.205f)return narrow?(byte)3:(byte)2;
                    if(o>=.136f)return 0;
                    if(narrow)return Abs(x)<.15f||Abs(y)<.14f?(byte)3:(byte)1;
                    float theta=(float)Math.Atan2(y,x)+phase+(special?.42f:0);
                    return Math.Cos(theta*3)>-.10?(byte)3:(byte)1;
                case 3: // A blocked aperture; bright bolted face, black slot.
                    if(Box(x,y,-.28f,.28f,-.27f,.27f))
                    {
                        if(Box(x,y,-.17f,.15f,-.14f,.14f))return 1;
                        if(Abs(x)>.20f&&Abs(y)>.18f)return 2;
                        return 3;
                    }
                    return Abs(y-.35f)<.075f && Abs(x)<.25f?(byte)2:(byte)0;
                case 4: // One crisp crescent, optional secondary phase rather than tiny particles.
                    if(narrow)
                    {
                        if(Sq(x+.06f)+Sq(y)>.19f)return 0;
                        return Sq(x-.135f-phase*.15f)+Sq(y-.029f)<.118f?(byte)1:(byte)3;
                    }
                    float moon=Sq(x+.05f)+Sq(y);
                    if(moon<.146f)return Sq(x-.10f-phase*.10f)+Sq(y+.095f)<.115f?(byte)1:(byte)3;
                    if(special&&!narrow&&Sq(x-.28f)+Sq(y-.18f)<.019f)return 2;
                    return 0;
                case 5: // A railway plate clipped by a square missing tab.
                    if(!Box(x,y,-.40f,.40f,-.27f,.27f))return 0;
                    if(x>(narrow?.035f:.14f)&&y<.03f)return 1;
                    return Abs(y)>.16f||x<-.27f?(byte)3:(byte)2;
                case 6: // Staggered rows survive if replaced by three solid dots on an edge rail.
                    float b=narrow?u*3+phase*.25f:u*4+(y>.03f?.43f:0)+phase*.30f;
                    float c6=b-(float)Math.Floor(b)-.5f;
                    if(Sq(c6)+Sq((narrow?y:Abs(y)-.19f)*1.35f)<(special?.071f:.049f))return 3;
                    return Abs(y)<.31f?(byte)1:(byte)0;
                case 7: // Telegraph chevron with blunt, high-contrast direction notch.
                    float tip=Abs(y)*.68f;
                    if(Abs(x-(.29f-tip-phase*.11f))<(narrow?.16f:.11f)&&Abs(y)<.36f)return 3;
                    if(Abs(x-(.05f-tip-phase*.11f))<.09f&&Abs(y)<.30f)return 1;
                    if(Abs(y)<.09f&&x<-.13f)return 2;
                    return 0;
                default: return 0;
            }
        }
    }
}
