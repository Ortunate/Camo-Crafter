using System;
using System.Collections.Generic;
using System.Linq;

namespace CsSkin.Mod
{
    internal static partial class HandKit
    {
        private sealed partial class TicketCounter
        {
            private static IEnumerable<GameItem> DepotPowerSources(int charge)
            {
                var grid=WorkshopInventory.Main;
                if(grid==null)yield break;
                foreach(var host in grid.childItems)
                {
                    if(host==null || host.parentInventory!=grid || !Available(host))continue;
                    if(Charged(host,charge))yield return host;
                    foreach(var tool in host.FindAllChildItems())
                    {
                        if(tool?.parentInventory is GameSlotInventory slot && slot.GetParentItem()==host &&
                            Available(tool) && Charged(tool,charge))yield return tool;
                    }
                }
            }
            private static bool Available(GameItem item)=>item.unitCount==1 && !item.isDebugMenu && GeneralHelper.IsItemOwned(item) &&
                !item.IsTag(GeneralHelper.DISPLAY_ONLY_TAG) && !Transactions.IsQuoted(item) &&
                !StolenHelper.IsStolenItem(item) && !ContrabandHelper.IsContraband(item);
            private static bool Charged(GameItem item,int required)=>item.IsTag(MachineTurboBoosterAdv.TURBO_BOOST_HYPERTECH) &&
                item.GetTagReadonly(MachineTurboBoosterAdv.CURRENT_CHARGE_TAG)?.GetInt()>=required;
            public int ChargedBooster(int required)=>DepotPowerSources(required).Select(i=>i.GetUniqueID()).OrderBy(id=>id).FirstOrDefault();
            public bool SpendCharge(int id,int required,Action commit)
            {
                var source=DepotPowerSources(required).FirstOrDefault(item=>item.GetUniqueID()==id);
                if(source==null)return false;
                bool posted=false;
                source.ModifyTag(MachineTurboBoosterAdv.CURRENT_CHARGE_TAG,tag=>{
                    int before=tag.GetInt();
                    if(before<required || posted)return;
                    tag.Enable().SetInt(before-required);
                    commit();posted=true;
                },false);
                if(posted)MachineTurboBoosterAdv.RefreshHypertechReady(source);
                return posted;
            }
        }
    }
}
