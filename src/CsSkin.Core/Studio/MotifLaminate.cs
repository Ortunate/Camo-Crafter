using System;
namespace CsSkin.Core
{
    internal static class MotifLaminate
    {
        internal static int Sample(int variant,float u,float v,uint seed,bool tiny)
        {
            float y=v-.5f, x=u-.5f;
            if(tiny) return variant switch {
                0=>Math.Abs(x+.07f)+Math.Abs(y)*.30f<.22f?2:Math.Abs(x+.08f)<.31f?1:0,
                1=>Math.Abs(y-x*.48f)<.13f?2:y<0?1:0,
                2=>u<.32f||u>.72f?1:Math.Abs(y)>.21f?0:2,
                3=>Math.Abs(x)<.19f?0:Math.Abs(x)<.30f?2:1,
                4=>v<(u<.47f?.30f:.67f)?2:v<.83f?1:0,
                5=>Math.Abs(y)<.16f+u*.28f?(y<0?2:1):0,
                6=>u<.18f||u>.82f?2:u<.29f||u>.71f?1:0,
                _=>u+v*.58f<.50f?2:u+v*.58f<.84f?1:0};
            switch(variant)
            {
                case 0: // Off-center, nested onion cross-section.
                    float r=(u-.38f)*(u-.38f)+y*y*.40f;
                    return r<.010f?0:r<.044f?2:r<.081f?1:r<.105f?0:r<.15f?1:0;
                case 1: // Grain wraps around a longitudinal knot instead of tiling.
                    float knot=(u-.68f)*(u-.68f)+y*y*.38f;
                    float grain=v-.16f*(float)Math.Sin(u*8f);
                    return knot<.013f?0:knot<.028f?2:Math.Abs(grain-.55f)<.06f?1:Math.Abs(grain-.26f)<.05f?2:0;
                case 2: // Three discontinuous flakes of differing thickness.
                    if(u>.09f&&u<.45f&&Math.Abs(v-.23f-u*.32f)<.11f)return 1;
                    if(u>.37f&&u<.92f&&Math.Abs(v-.82f+(u-.37f)*.43f)<.096f)return 2;
                    return u>.54f&&u<.84f&&v>.15f&&v<.24f?1:0;
                case 3: // Tight dark lines between open outer fields.
                    float p=v+u*.13f;
                    return Math.Abs(p-.50f)<.10f?(((int)(p*43f)&1)==0?0:1):Math.Abs(p-.50f)<.14f?2:1;
                case 4: // Beds displaced at a diagonal break.
                    float f=v+(u>.47f+v*.18f?.24f:0f);
                    return Math.Abs(f-.35f)<.076f?2:Math.Abs(f-.63f)<.09f?1:f>.82f?1:0;
                case 5: // Diverging spar ribs and a negative center.
                    float span=.06f+u*.32f;
                    return Math.Abs(Math.Abs(y)-span)<.065f?2:Math.Abs(y)<span*.68f?1:0;
                case 6: // Both exposed cross-sections bracket a solid jacket.
                    if(u>.26f+v*.06f&&u<.76f-v*.05f)return 0;
                    return Math.Abs(y)<.14f?2:Math.Abs(y)<.32f?1:3;
                default: // Trimmed rings whose center lies off the material.
                    float q=(u+.12f)*(u+.12f)+(v-.19f)*(v-.19f)*.67f;
                    return q<.12f?1:q<.22f?2:q<.33f?0:q<.45f?1:0;
            }
        }
    }
}
