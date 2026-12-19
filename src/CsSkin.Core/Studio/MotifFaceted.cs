using System;

namespace CsSkin.Core
{
    // Palette roles: 0 ground, 1 middle facet, 2 highlight, 3 exposed substrate.
    // All designs have fixed geometry; seed is reserved for independent native wear.
    internal static class MotifFaceted
    {
        internal static int Sample(int variant,float u,float v,uint seed,bool tiny)
        {
            if (tiny) return Tiny(variant,u,v);
            switch (variant)
            {
                case 0: // Kiln window: a trapezoid in a wide diagonal face.
                    float x=u+.39f*(v-.5f);
                    return x>.35f && x<.62f && v>.22f && v<.69f ? 2 : x>.31f && x<.73f ? 1 : 0;
                case 1: // Juniper smoke: stacked offset faces taper to a point.
                    if (u>.28f && u<.87f && v>.27f-.37f*(u-.28f) && v<.45f-.29f*(u-.28f)) return 2;
                    return u>.14f && u<.78f && v>.42f-.28f*(u-.14f) && v<.77f-.55f*(u-.14f) ? 1 : 0;
                case 2: // Nacre: two shallow chevrons enclose a dark interval.
                    float z=v-.52f*Math.Abs(u-.53f);
                    return z>.48f && z<.59f ? 2 : z>.23f && z<.41f ? 1 : 0;
                case 3: // Rose bronze: off-center pentagon, with a quiet dark margin.
                    if(u>.16f && u<.72f && v>.16f && v<.79f && u+.5f*v<1.04f && u+v>.50f)
                        return v<.26f && u<.60f ? 2 : 1;
                    return 0;
                case 4: // Foil: three unequal pieces with deliberate bare seams.
                    if (v<.31f || v>.68f) return 0;
                    if (Near(u+.09f*v,.31f,.024f) || Near(u-.10f*v,.65f,.023f)) return 3;
                    return u<.35f || (u>.72f && v<.51f) ? 2 : 1;
                case 5: // Lagoon: rear bend, not a stripe that crosses the whole piece.
                    float leg = .64f + .56f*Math.Abs(v-.48f);
                    if (u>=leg && u<leg+.09f) return 2;
                    return u>leg-.20f && u<leg+.13f ? 1 : 0;
                case 6: // Plum: two opposing planes separated by a short ridge.
                    if(u>.34f && u<.66f && Near(v,.53f,.07f))return 2;
                    return (u<.49f && v>.53f+(u-.25f)*.30f)||(u>.51f && v<.53f+(u-.75f)*.38f) ? 1 : 0;
                case 7: // Titanium: one clipped cool face, the opposite end remains dark.
                    if(u<.51f || v<.22f+.46f*Math.Max(0,u-.72f) || v>.85f-.28f*(u-.51f))return 0;
                    return u>.80f && v<.66f ? 2 : 1;
                default:return 0;
            }
        }

        private static bool Near(float x,float y,float w)=>Math.Abs(x-y)<w;
        private static int Tiny(int variant,float u,float v)
        {
            // A dedicated symbol for each finish; do not shrink the full motif.
            switch(variant)
            {
                case 0: return u>.29f&&u<.65f&&v>.16f&&v<.82f ? 2 : u>.26f&&u<.74f ? 1 : 0;
                case 1: return u>.37f&&u<.85f&&v<.30f+.29f*(1-u) ? 2 : u>.17f&&u<.69f&&v>.43f ? 1 : 0;
                case 2: return Near(v-.57f*Math.Abs(u-.50f),.37f,.16f) ? 2 : v>.60f ? 1 : 0;
                case 3: return u>.20f&&u<.63f&&v+u>.54f&&v+.40f*u<1.01f ? (v<.38f?2:1) : 0;
                case 4: return u<.22f ? 2 : u<.38f ? 3 : u<.73f ? 1 : u>.84f ? 2 : 0;
                case 5: return u>.52f&&v>.61f || u>.76f ? (u>.74f&&v>.58f ? 2:1) : 0;
                case 6: return u>.34f&&u<.69f&&Near(v,.50f,.19f) ? 2 : (u<.48f?v>.50f:v<.50f) ? 1 : 0;
                case 7: return u>.72f ? v<.36f ? 0 : 2 : u>.46f&&v>.29f ? 1 : 0;
                default:return 0;
            }
        }
    }
}
