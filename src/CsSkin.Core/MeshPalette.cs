using System;
using System.Linq;

namespace CsSkin.Core
{
    public enum MeshTint { Standard, Dark, Light }

    public static class MeshPalette
    {
        public const string Sprite = "glock_receiver";
        public const string Atlas = "Items/items_weapons_ranged_energy";
        public const int Yield = 6;
        public static int MeshInput(MeshTint tint) => tint == MeshTint.Dark ? 4 :
            tint == MeshTint.Light ? 6 : throw new ArgumentException("Select a palette recipe.");
        public static int EliteInput(MeshTint tint) => 8 - MeshInput(tint);
        public static int Impurity(MeshTint tint) => (MeshInput(tint) * 1000 + EliteInput(tint) * 3800) / 8;
        public static ItemSkinState Coat(MeshTint tint, int passes)
        {
            int q = Impurity(tint);
            int first = 800 + q / 2;
            int wear = passes == 1 ? first : passes == 2 ? Math.Min(first, Math.Max(400 + 4*q/10, first-1000)) :
                throw new ArgumentOutOfRangeException(nameof(passes));
            return ItemSkinState.TintedMesh(tint,wear,BoxCutterTreatment.StarterSeed);
        }
        public static bool Unlocked(string book) => WorkshopSample.Pages(book).Any(p => p.State.OldPatch != null);
        public static bool Mix(ITicketCounter c, int previewDay, MeshTint tint)
        {
            if (!c.Open || c.Day != previewDay || !Unlocked(c.SampleBook) ||
                c.Record.Length != 0 && !WorkshopTicket.Read(c.Record).Finished ||
                !HandKitStock.Read(c.Tin, out var stock) || !stock.TryMix(c.Day,tint,out string next)) return false;
            // Both lots, the output jar and today's session change in a single native mod-data value.
            c.Tin = next;
            return true;
        }
    }
}
