using CsSkin.Core;

namespace CsSkin.Mod
{
    internal static partial class HandKit
    {
        internal static bool FreeEligible(GameItem item)
        {
            if (!ArtisanOpen || item == null || item.isDebugMenu || item.unitCount != 1 ||
                !FreeCoating.Supports(item.spriteAtlasPath, item.spritePath) ||
                !GeneralHelper.IsItemOwned(item) || item.IsTag(GeneralHelper.DISPLAY_ONLY_TAG) ||
                WorkshopTicket.HoldsDailyBench(tickets) || Transactions.IsQuoted(item) || CrewHeld(item)) return false;
            var grid = WorkshopInventory.Main;
            if (grid == null || item.parentInventory != grid || !grid.childItems.Contains(item)) return false;
            var raw = ModEntry.Raw(item);
            return raw == "" || ItemSkinState.Decode(raw)?.SkinId == "";
        }

        internal static HandKitOrder FreeOrder(GameItem item) =>
            new HandKitOrder(new Counter(item), item.spritePath);

        private sealed class Counter : IHandKitCounter
        {
            private readonly GameItem item;
            private readonly string sprite;
            private readonly int id;
            internal Counter(GameItem item)
            {
                this.item = item;
                sprite = item.spritePath;
                id = item.uniqueId;
            }
            public int Day => tickets.Day;
            public bool Eligible => FreeEligible(item) && item.spritePath == sprite && item.uniqueId == id;
            public string ItemState { get => ModEntry.Raw(item); set => ModEntry.Write(item, value); }
            public string Stock { get => tickets.Tin; set => tickets.Tin = value; }
        }
    }
}
