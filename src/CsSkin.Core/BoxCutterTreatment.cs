using System;

namespace CsSkin.Core
{
    public static class BoxCutterTreatment
    {
        public const string Finish = "harbor_teal";
        public const string Atlas = "Items/items_weapons_melee";
        public const string SpriteName = "box_cutter";
        public const uint StarterSeed = 123;
        public const int Dose = 4;
        public const int TinCapacity = 8;
        public const int StarterImpurity = 2400;

        public static ItemSkinState Preview(bool clip, int impurity = StarterImpurity)
        {
            if (impurity < 0 || impurity > 10000) throw new ArgumentOutOfRangeException(nameof(impurity));
            return new ItemSkinState(Finish, 800 + impurity / 2, StarterSeed, clip);
        }

        private static bool Swatch(CosmeticPixel c, int r, int g, int b) =>
            Math.Abs(c.R * 255 - r) < .6f && Math.Abs(c.G * 255 - g) < .6f && Math.Abs(c.B * 255 - b) < .6f;

        private static float Grain(uint seed, int x, int y)
        {
            uint n = unchecked(seed ^ (uint)x * 73856093u ^ (uint)y * 19349663u);
            n ^= n >> 16;
            n = unchecked(n * 0x7feb352du);
            return ((n ^ (n >> 15)) & 65535) / 65535f;
        }

        internal static CosmeticPixel[] RenderMate(CosmeticPixel[] source,ItemSkinState state)
        {
            var result=(CosmeticPixel[])source.Clone();
            for (int i=0;i<source.Length;i++)
            {
                int x=i%80,y=15-i/80;
                var p=source[i];
                if (x>=30 || p.A<.5f) continue;
                bool lip=Swatch(p,95,104,104);
                if (!lip && !Swatch(p,68,70,76)) continue;
                int position=x+(y-3)/2;
                if (state.KeepStripe && position>=10 && position<17) continue;
                bool ivory=state.RegisterBars && ((position>=9 && position<14) || (position>=26 && position<29));
                float grain=Grain(state.Seed,x/2,y/2);
                bool worn=.64f*grain+.36f*Grain(state.Seed^83u,x,y)<state.WearUnits/10000f*(lip?.94f:.67f);
                // The kitchen knife's grey grip shows its original material through the paint.
                if (worn) continue;
                float k=(grain>.62f?1.045f:1f)/255f;
                result[i]=new CosmeticPixel(k*(ivory?(lip?234:212):(lip?134:46)),
                    k*(ivory?(lip?226:191):(lip?206:150)),k*(ivory?(lip?187:134):(lip?187:144)),p.A);
            }
            return result;
        }
        internal static CosmeticPixel[] RenderPipe(CosmeticPixel[] source, ItemSkinState state)
        {
            var result = (CosmeticPixel[])source.Clone();
            for (int i = 0; i < source.Length; i++)
            {
                // Straight shaft only. Leave the end rim, coupling and elbow bare.
                int x = i % 80, y = 31 - i / 80;
                var p = source[i];
                if (x < 6 || x > 56 || y < 4 || y > 11 || p.A < .5f) continue;
                int position = x + y / 2;
                if (state.KeepStripe && position >= 20 && position < 31) continue;
                int tone = Swatch(p,138,191,187) ? 4 : Swatch(p,136,148,138) ? 3 :
                    Swatch(p,95,104,104) ? 2 : Swatch(p,68,70,76) ? 1 : Swatch(p,57,46,60) ? 0 : -1;
                if (tone < 0) continue;
                float grain = Grain(state.Seed, x / 2, y / 2);
                float chip = .64f * grain + .36f * Grain(state.Seed ^ 83u, x, y);
                if (chip < state.WearUnits / 10000f * (tone == 4 ? .94f : .67f)) continue;
                float k = (grain > .62f ? 1.045f : 1f) / 255f;
                var color = PipeTones[tone];
                result[i] = new CosmeticPixel(k * color.r, k * color.g, k * color.b, p.A);
            }
            return result;
        }

        private static readonly (int r, int g, int b)[] PipeTones =
            { (30, 55, 64), (31, 92, 96), (46, 150, 144), (85, 181, 165), (151, 223, 202) };

        internal static CosmeticPixel[] Render(CosmeticPixel[] source, int width, int height,
            string? atlas, string? name, ItemSkinState state)
        {
            var result = (CosmeticPixel[])source.Clone();
            if (atlas != Atlas || name != SpriteName || width != 64 || height != 16) return result;
            for (int i = 0; i < result.Length; i++)
            {
                int x = i % width, y = height - 1 - i / width;
                var pixel = source[i];
                if (pixel.A < .5f || x >= 40) continue;
                bool lip = Swatch(pixel, 204, 185, 135);
                if (!lip && !Swatch(pixel, 204, 119, 85)) continue;
                int stripe = x + y / 3;
                if (state.KeepStripe && stripe >= 12 && stripe < 20) continue;

                float grain = Grain(state.Seed, x / 2, y / 2);
                float chip = .64f * grain + .36f * Grain(state.Seed ^ 83u, x, y);
                float wear = state.WearUnits / 10000f;
                bool exposed = chip < wear * (lip ? .94f : .67f);
                float shade = grain > .62f ? 1.045f : 1f;
                int r = exposed ? (lip ? 157 : 99) : (lip ? 134 : 46);
                int g = exposed ? (lip ? 165 : 114) : (lip ? 206 : 150);
                int b = exposed ? (lip ? 162 : 117) : (lip ? 187 : 144);
                if (state.RegisterBars && !exposed)
                {
                    // Index from the upper rim. Both bars continue across the slider opening.
                    int position=x+(y-3)/2;
                    if ((position>=11 && position<17) || (position>=35 && position<39))
                    {
                        r=lip ? 234 : 212;
                        g=lip ? 226 : 191;
                        b=lip ? 187 : 134;
                    }
                }
                result[i] = new CosmeticPixel(r * shade / 255, g * shade / 255, b * shade / 255, pixel.A);
            }
            return result;
        }
    }
}
