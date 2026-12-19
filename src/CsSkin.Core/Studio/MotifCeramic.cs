using System;
namespace CsSkin.Core
{
    internal static class MotifCeramic
    {
        private static bool Band(float a,float b,float w)=>Math.Abs(a-b)<w;
        private static float Sq(float x)=>x*x;
        private static bool Oval(float u,float v,float x,float y,float a,float b)=>
            Sq((u-x)/a)+Sq((v-y)/b)<1;
        internal static int Sample(int variant,float u,float v,uint seed,bool tiny)
        {
            switch(variant)
            {
                case 0: // Salt builds in two asymmetrical edge pockets.
                    if ((v<.18f && u<.36f)||(v>.79f && u>.64f))return 1;
                    return (v<(tiny?.34f:.24f)&&u<.37f)||(v>(tiny?.66f:.73f)&&u>.63f)?2:0;
                case 1: // A long suspended drop and two shorter siblings.
                    if(Oval(u,v,.45f,.40f,tiny?.12f:.073f,.39f))return 2;
                    if(!tiny&&(Oval(u,v,.24f,.22f,.052f,.19f)||Oval(u,v,.71f,.14f,.063f,.13f)))return 2;
                    return v<.10f?1:0;
                case 2: // An anchored Y, with only one optional hairline.
                    float join=.43f,w=tiny?.091f:.037f;
                    if(u<join && Band(v,.48f-.52f*(join-u),w))return 2;
                    if(u<join && Band(v,.48f+.49f*(join-u),w))return 2;
                    if(u>=join && Band(v,.48f+.17f*(u-join),w))return 2;
                    if(!tiny&&u>.62f&&Band(v,.52f-.65f*(u-.62f),.021f))return 1;
                    return 0;
                case 3: // Cobalt folded corner on quiet porcelain.
                    float a=tiny?.15f:.085f;
                    if((u>.55f&&v<a+.14f)||(u>.83f-a*.4f&&v<.66f))return 2;
                    return !tiny&&u>.79f&&v<.71f?1:0;
                case 4: // Viscous honey pools into a single low scrolled wave.
                    float wave=.73f+(tiny?.09f:.13f)*(1-4*Sq(u-.47f));
                    return v>wave+.08f?1:v>wave-(tiny?.09f:.05f)?2:0;
                case 5: // Rounded overlapping scallops, not metallic facets.
                    if(Oval(u,v,.30f,-.03f,tiny?.20f:.17f,.55f)||
                        Oval(u,v,.68f,-.04f,tiny?.20f:.21f,.48f))return 2;
                    return v<.26f?1:0;
                case 6: // An ivory crescent cut by an off-axis ink disc.
                    if(Oval(u,v,.51f,.53f,tiny?.35f:.33f,.62f) &&
                       !Oval(u,v,.45f,.34f,tiny?.30f:.28f,.59f))return 2;
                    return u<.28f?1:0;
                case 7: // An irregular lip over exposed-looking fired clay.
                    float lip=.25f+(u<.32f?.07f:u<.69f?-.05f:.03f);
                    if(v<lip)return 2;
                    return v>(tiny?.66f:.80f)?3:1;
                default:return 0;
            }
        }
    }
}
