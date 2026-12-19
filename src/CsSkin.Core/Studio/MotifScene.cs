using System;
namespace CsSkin.Core
{
    internal static class MotifScene
    {
        private static float D(float u,float v,float x,float y) { float a=(u-x)*1.5f,b=v-y; return a*a+b*b; }
        private static bool Box(float u,float v,float a,float b,float c,float d)=>u>=a&&v>=b&&u<=c&&v<=d;
        internal static int Sample(int variant,float u,float v,uint seed,bool tiny)
        {
            switch(variant)
            {
                case 0: // One sunset behind the lower rim of the porthole.
                    float d=D(u,v,.46f,.49f);
                    if(d>.173f)return 0;
                    if(d>.125f)return 1;
                    return v<.51f&&D(u,v,.45f,.51f)<(tiny?.086f:.054f)?2:0;
                case 1: // Offset eclipse rim, asymmetrical occlusion.
                    if(D(u,v,.46f,.51f)>(tiny?.166f:.137f))return 0;
                    if(D(u,v,.53f,.47f)<.106f)return 0;
                    return 2;
                case 2: // Sparse stars and a bowed long transit path.
                    float track=.30f+.40f*u+.10f*(u-.5f)*(u-.5f);
                    if(Math.Abs(v-track)<(tiny?.10f:.060f)&&u>.09f&&u<.90f)return 1;
                    if(D(u,v,.63f,.32f)<.016f||(!tiny&&D(u,v,.31f,.75f)<.009f))return 2;
                    return 0;
                case 3: // Sand whale: heavy bowed back, negative notch and split tail.
                    if(u>.18f&&u<.66f&&v>.33f+(u-.42f)*(u-.42f)*2&&v<.63f-(u-.42f)*(u-.42f))return 2;
                    if(u>=.58f&&u<.85f&&Math.Abs(v-.53f-(u-.62f)*.37f)<.095f+(u>.74f?.06f:0))
                        return u>.76f&&Math.Abs(v-.59f)<.06f?0:2;
                    return 0;
                case 4: // Lighthouse: beam widens to the right from a stub tower.
                    if(Box(u,v,.23f,.40f,.34f,.77f))return 1;
                    if(u>.29f&&u<.86f&&Math.Abs(v-(.43f-(u-.29f)*.16f))<.055f+(u-.29f)*.31f)return 2;
                    return 0;
                case 5: // A single star enclosed in a tilted bottle.
                    float w=v-u*.35f;
                    if(u>.17f&&u<.72f&&w>.28f&&w<.60f)
                    {
                        if(u<.25f||u>.64f||w<.36f||w>.53f)return 1;
                        return D(u,v,.43f,.59f)<(tiny?.031f:.018f)?2:0;
                    }
                    return Box(u,w,.67f,.37f,.85f,.51f)?1:0;
                case 6: // Four drifting slivers; tiny layouts omit only the least prominent.
                    if(Box(u,v,.22f,.58f,.38f,.76f)||Box(u,v,.49f,.22f,.65f,.40f))return 2;
                    if(Box(u,v,.71f,.56f,.83f,.69f)||(!tiny&&Box(u,v,.34f,.25f,.43f,.37f)))return 1;
                    return 0;
                case 7: // Bright last-train doorway with perspective spill.
                    if(Box(u,v,.45f,.21f,.62f,.64f))return 2;
                    float y=v-.59f;
                    if(y>0&&Math.Abs(u-.53f)<.094f+y*.54f)return 1;
                    return 0;
                default:return 0;
            }
        }
    }
}
