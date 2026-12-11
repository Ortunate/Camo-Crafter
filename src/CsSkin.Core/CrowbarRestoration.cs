using System;

namespace CsSkin.Core
{
    // This owner brings a worn Fade shaft. Store the resolved RGB of the masked area
    // so another pass or a later change to Fade cannot repaint the surviving patch.
    public static class CrowbarRestoration
    {
        public static readonly ItemSkinState Incoming = new ItemSkinState("fade", 3300, 57);
        public const string Uniform = "0";
        private const int Left = 24, Top = 5, Width = 26, Height = 8;
        private const int ByteCount = Width * Height * 3;

        private static int Offset(int index)
        {
            int x = index % CrowbarSurface.Width;
            int y = CrowbarSurface.Height - 1 - index / CrowbarSurface.Width;
            int slant = (y - Top) / 2;
            if (y < Top || y >= Top + Height || x < Left + 3 - slant || x >= Left + Width - slant)
                return -1;
            return ((y - Top) * Width + x - Left) * 3;
        }

        private static byte Channel(float value) => (byte)Math.Round(Math.Max(0, Math.Min(1, value)) * 255);
        public static string Capture(CosmeticPixel[] source)
        {
            var surface = CrowbarSurface.Prepare(source);
            var old = CrowbarSurface.Render(surface, Incoming);
            var bytes = new byte[ByteCount];
            int captured = 0;
            for (int i = 0; i < old.Length; i++)
            {
                int offset = Offset(i);
                if (offset < 0 || surface.Regions[i] != 3) continue;
                captured++;
                bytes[offset] = Channel(old[i].R);
                bytes[offset + 1] = Channel(old[i].G);
                bytes[offset + 2] = Channel(old[i].B);
            }
            if (captured == 0) throw new ArgumentException("Incoming crowbar has no visible paint inside the clip.");
            return Convert.ToBase64String(bytes).Replace('/', '_');
        }

        internal static bool Valid(string patch)
        {
            if (patch == Uniform) return true;
            if (patch.Length != (ByteCount + 2) / 3 * 4) return false;
            try
            {
                var bytes = Convert.FromBase64String(patch.Replace('_', '/'));
                return bytes.Length == ByteCount && Convert.ToBase64String(bytes).Replace('/', '_') == patch;
            }
            catch (FormatException) { return false; }
        }

        internal static void Apply(CrowbarSurface.Surface surface, CosmeticPixel[] paint, string patch)
        {
            var bytes = patch == Uniform ? null : Convert.FromBase64String(patch.Replace('_', '/'));
            for (int i = 0; i < paint.Length; i++)
            {
                if (surface.Regions[i] != 3) paint[i] = surface.Substrate[i];
                else if (bytes != null)
                {
                    int offset = Offset(i);
                    if (offset >= 0)
                        paint[i] = new CosmeticPixel(bytes[offset] / 255f, bytes[offset + 1] / 255f,
                            bytes[offset + 2] / 255f, paint[i].A);
                }
            }
        }
    }
}
