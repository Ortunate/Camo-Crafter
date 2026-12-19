using CsSkin.Core;

namespace CsSkin.Mod
{
    internal static partial class HandKit
    {
        private static bool Bare(string raw)=>raw=="" || ItemSkinState.Decode(raw)?.SkinId=="";
        internal static string? FreeHint(GameItem item,string raw)
        {
            if(!HeatRuntime.Ready || !PlayerStore.HasInstance || !FreeCoating.Supports(item.spriteAtlasPath,item.spritePath) ||
                !Bare(raw))return null;
            return ArtisanOpen?L("kit_hint",FreeCoating.Dose(item.spritePath)):L("licence_news");
        }

        internal static bool FreeEligible(GameItem item)
        {
            if (!ArtisanOpen || WorkshopTicket.HoldsDailyBench(tickets)) return false;
            var grid = WorkshopInventory.Main;
            return grid!=null && FreeOnShelf(item,grid) && grid.childItems.Contains(item);
        }

        // The native inventory getter creates a list. Enumerate it once per
        // workbench refresh, then validate membership again on confirmation.
        private static bool FreeOnShelf(GameItem item,GameGridInventory grid)=>
            item!=null && item.parentInventory==grid && !item.isDebugMenu && item.unitCount==1 &&
            FreeCoating.Supports(item.spriteAtlasPath,item.spritePath) && GeneralHelper.IsItemOwned(item) &&
            !item.IsTag(GeneralHelper.DISPLAY_ONLY_TAG) && Bare(ModEntry.Raw(item)) &&
            !Transactions.IsQuoted(item) && !CrewHeld(item);

        internal static HandKitOrder FreeOrder(GameItem item) =>
            new HandKitOrder(new Counter(item), item.spritePath);

        private sealed class Counter : IHandKitCounter
        {
            private readonly GameItem item;
            private readonly string sprite;
            private readonly int id;
            private readonly PlayerStore shop=PlayerStore.Instance;
            private readonly System.Collections.Generic.Dictionary<string,string> data=tickets.Data;
            internal Counter(GameItem item)
            {
                this.item = item;
                sprite = item.spritePath;
                id = item.uniqueId;
            }
            public int Day => tickets.Day;
            public bool Eligible => ArtisanOpen && ReferenceEquals(shop,PlayerStore.Instance) && ReferenceEquals(data,tickets.Data) &&
                item.spritePath == sprite && item.uniqueId == id && FreeEligible(item) && WorkshopOrderBook.HasOwnedKit;
            public string ItemState { get => ModEntry.Raw(item); set => ModEntry.Write(item, value); }
            public string Stock { get => tickets.Tin; set => tickets.Tin = value; }
        }
    }
}
