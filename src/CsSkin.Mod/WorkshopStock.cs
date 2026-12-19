using System;
using System.Collections.Generic;
using CsSkin.Core;

namespace CsSkin.Mod
{
    internal static partial class HandKit
    {
        private static int AsIs(GameItem? item)
        {
            if(item==null) return 0;
            long value=item.GetCurrentValue(false,false,true,false,0);
            return (int)Math.Max(0,Math.Min(int.MaxValue,value));
        }

        private static IEnumerable<GameItem> FinishedStock()
        {
            var items=WorkshopInventory.Main?.childItems;
            if(items==null) yield break;
            var pair=StationPair.Current(tickets.Data);
            var order=tickets.Record==""?null:WorkshopTicket.Read(tickets.Record);
            foreach(var i in items)
            {
                if(i==null || PaintDealer.Maximum(i.spritePath)==0 || SkinCatalog.Find(ModEntry.State(i)?.SkinId??"")==null) continue;
                int id=i.GetUniqueID();
                if(order!=null && !order.Finished && order.ItemId==id || pair?.Step==PairStep.Booked && (id==pair.Cutter || id==pair.Knife)) continue;
                if(TicketCounter.Find(id,i.spritePath)==i) yield return i;
            }
        }

        private sealed partial class TicketCounter
        {
            internal static GameItem? Find(int id,string sprite=BoxCutterTreatment.SpriteName)
            {
                var grid = WorkshopInventory.Main;
                if (grid == null) return null;
                foreach (var i in grid.childItems)
                    if (i != null && i.uniqueId == id && LooseStock(i,grid,sprite)) return i;
                return null;
            }
            private static bool LooseStock(GameItem i,GameGridInventory grid,string sprite) =>
                        i.parentInventory == grid && i.spritePath == sprite && i.spriteAtlasPath == (sprite==MeshPalette.Sprite?MeshPalette.Atlas:BoxCutterTreatment.Atlas) &&
                        i.unitCount == 1 && !i.isDebugMenu && GeneralHelper.IsItemOwned(i) && !i.IsTag(GeneralHelper.DISPLAY_ONLY_TAG) &&
                        !Transactions.IsQuoted(i) && !ContrabandHelper.IsContraband(i) && !StolenHelper.IsStolenItem(i) && i.MayRemove() &&
                        i.FindAllChildItems().Count == 0;
        }
    }
}
