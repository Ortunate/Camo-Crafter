using CsSkin.Core;
using HarmonyLib;

namespace CsSkin.Mod
{
    [HarmonyPatch(typeof(MachineTurboBoosterAdv),nameof(MachineTurboBoosterAdv.BoostMachine))]
    internal static class DepotSharedShift
    {
        internal static void Prefix()
        {
            if(HeatRuntime.Ready && PlayerStore.HasInstance)
                DepotBatch.MarkNativeBoost(PlayerStore.Instance.ModData(),StoreStation.GetDayCounter());
        }
    }

    // Both native Hypertech targeting predicates ask IsTurboReady about the source tool.
    [HarmonyPatch(typeof(MachineTurboBoosterAdv),nameof(MachineTurboBoosterAdv.IsTurboReady))]
    internal static class DepotBoosterBooking
    {
        private static string? lastReceipt;
        private static DepotBatch? lastOrder;
        internal static void Postfix(GameItem __0,ref bool __result)
        {
            if(!__result || !HeatRuntime.Ready || !PlayerStore.HasInstance || __0==null ||
                !PlayerStore.Instance.ModData().TryGetValue(DepotBatch.Key,out var receipt))return;
            if(lastReceipt!=receipt){lastOrder=null;lastOrder=DepotBatch.Current(PlayerStore.Instance.ModData());lastReceipt=receipt;}
            if(lastOrder==null || lastOrder.Booster!=__0.uniqueId)return;
            int day=StoreStation.GetDayCounter();
            if(day>=lastOrder.Day && day<=lastOrder.Due)__result=false;
        }
    }
}
