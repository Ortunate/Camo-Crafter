using System;

namespace CsSkin.Core
{
    // Signage for fictional station inventory. The caller owns material masks and wear.
    internal static class MotifStation
    {
        private static bool Box(float u, float v, float x0, float y0, float x1, float y1) =>
            u >= x0 && u <= x1 && v >= y0 && v <= y1;
        private static float Abs(float z) => Math.Abs(z);

        internal static int Sample(int variant, float u, float v, uint seed, bool tiny)
        {
            // These are fixed graphic marks, not seed-based camouflage. Seed is used by wear.
            switch (variant)
            {
                case 0: // Beacon: T-headed spine.
                    if (Box(u,v,.17f,.43f,.82f,.61f) ||
                        Box(u,v,.69f,tiny?.25f:.16f,.82f,tiny?.77f:.85f)) return 2;
                    return Box(u,v,.14f,.35f,.85f,.69f)?1:0;
                case 1: // Service: unequal bars; cut an inset out of the broader bar.
                    if (Box(u,v,.22f,.14f,.40f,.86f) && !(v < .33f && u > .28f + v * .19f)) return 2;
                    if (Box(u,v,.57f,.23f,.67f,.77f)) return 2;
                    return Box(u,v,.14f,.09f,.75f,.91f)?1:0;
                case 2: // Sonar: offset semicircle with separate return.
                    if (Box(u,v,.69f,.35f,.83f,tiny?.63f:.58f)) return 2;
                    float dx=(u-.48f)*1.33f,dy=v-.50f;
                    float rr=dx*dx+dy*dy;
                    if(u<.51f && rr>(tiny?.047f:.065f) && rr<.16f) return 2;
                    return u<.56f && rr<.17f?1:0;
                case 3: // Airlock: inward-facing brackets and a quiet center.
                    if(v>.22f && v<.78f && (Abs(u-.25f)<.050f || Abs(u-.74f)<.050f)) return 2;
                    if((Abs(v-.24f)<.078f || Abs(v-.75f)<.078f) &&
                        ((u>.22f && u<.39f)||(u>.60f && u<.77f))) return 2;
                    return Box(u,v,.35f,.37f,.65f,.64f)?1:0;
                case 4: // Transfer: one offset elbow joining two square terminals.
                    if(Box(u,v,.16f,.61f,.34f,.84f)||Box(u,v,.68f,.15f,.85f,.37f)) return 2;
                    if (u >= .28f && u <= .73f && Abs(v - (u<.43f?.70f:u>.58f?.28f:.70f-(u-.43f)*2.8f)) < (tiny?.14f:.081f)) return 2;
                    return Box(u,v,.12f,.10f,.88f,.88f)?1:0;
                case 5: // Freight: horizontal arrow pointing into an orange receiving block.
                    if(Box(u,v,.74f,.19f,.89f,.81f)) return 2;
                    if(Box(u,v,.15f,.38f,.29f,.62f)||Box(u,v,.36f,.37f,.52f,.63f)||
                        (u>=.44f&&u<.69f&&Abs(v-.50f)<(.69f-u)*1.68f)) return 2;
                    return Box(u,v,.10f,.27f,.90f,.73f)?1:0;
                case 6: // Night guide: unequal segments around an ivory square pin.
                    if(Box(u,v,.48f,.23f,.59f,.47f)||Box(u,v,.15f,.29f,.42f,.43f)||
                        Box(u,v,.51f,.48f,.57f,.75f)||Box(u,v,.64f,.66f,.80f,.82f)) return 2;
                    return Box(u,v,.12f,.21f,.82f,.85f)?1:0;
                case 7: // Cold bay: thick open frame around deliberately bare substrate.
                    if(Box(u,v,.33f,.34f,.69f,.66f)) return 3;
                    if(Box(u,v,.21f,.18f,.34f,.82f)||Box(u,v,.21f,.70f,.80f,.84f)||
                        Box(u,v,.21f,.17f,.79f,.32f)||Box(u,v,.70f,.17f,.81f,.43f)||
                        Box(u,v,.70f,.65f,.81f,.84f)) return 2;
                    return 0;
                default:
                    return 0;
            }
        }
    }
}
