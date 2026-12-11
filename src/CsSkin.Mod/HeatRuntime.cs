using CsSkin.Core;
using HarmonyLib;

namespace CsSkin.Mod
{
    internal static class HeatRuntime
    {
        private const string DataKey="heat_state";
        private static bool ready;
        private static HeatEventState? current;
        private static bool invalid;
        internal static HeatEventState? Current => ready && !invalid?current:null;
        internal static bool Ready => ready;
        internal static void Enable()
        {
            ModHook.OnGameLoadedInit+=Reset;
            ModHook.OnGameLoadedEarly+=Restore;
            ModHook.OnGameLoadedLate+=StationHeatEvent.Sync;
            ModHook.OnNewGameStarted+=NewRun;
            ModHook.OnWakingUpLate+=Wake;
        }
        internal static void Disable()
        {
            ModHook.OnGameLoadedInit-=Reset;
            ModHook.OnGameLoadedEarly-=Restore;
            ModHook.OnGameLoadedLate-=StationHeatEvent.Sync;
            ModHook.OnNewGameStarted-=NewRun;
            ModHook.OnWakingUpLate-=Wake;
            StationHeatEvent.Remove();
            Reset();
        }
        internal static void Reset() { ready=false; current=null; invalid=false; Transactions.Clear(); }
        private static void NewRun(string _) { Restore(); StationHeatEvent.Sync(); }
        private static void Wake() { Refresh(); StationHeatEvent.Sync(); }
        internal static void Restore()
        {
            Reset();
            if(!PlayerStore.HasInstance) return;
            string saved=ModHelper.GetModData(ModEntry.Id,DataKey,"");
            current=saved==""?null:HeatEventState.Decode(saved);
            invalid=saved!="" && current==null;
            ready=true;
            if(invalid) ModEntry.Warning("Unrecognized heat state retained; heat disabled for this run session.");
            Refresh();
        }
        internal static void Refresh()
        {
            if(!ready || invalid || !PlayerStore.HasInstance) return;
            int day=StoreStation.GetDayCounter();
            if(day<0) return;
            HeatEventState next;
            try { next=current==null?HeatService.Start(day,0xA341316Cu,Settings.CycleDays,Settings.BroadChance,Settings.PositiveChance):HeatService.Advance(current,day,Settings.CycleDays,Settings.BroadChance,Settings.PositiveChance); }
            catch(System.ArgumentOutOfRangeException ex)
            {
                invalid=true;
                ModEntry.Warning("Heat advancement rejected; saved event retained: "+ex.Message);
                return;
            }
            if(ReferenceEquals(next,current)) return;
            current=next;
            ModHelper.SetModData(ModEntry.Id,DataKey,next.Encode());
            ModEntry.Log("Heat cycle: "+next.Encode());
        }
        internal static void Force(bool broad,bool positive)
        {
            if(!ready || invalid || current==null) return;
            var skin=SkinCatalog.Find(Settings.FixedSkin)??SkinCatalog.Find("redline")!;
            current=HeatService.Force(current,broad?new HeatSelector("",skin.Pool):new HeatSelector(skin.Id,null),positive);
            ModHelper.SetModData(ModEntry.Id,DataKey,current.Encode());
            ModEntry.Log("Development heat override: "+current.Encode());
            StationHeatEvent.Sync();
        }
        internal static PricingContext Capture() => new PricingContext(Settings.BaseShare,Current,Settings.Balance,true);
    }
    [HarmonyPatch(typeof(PlayerStore),"StartNewGame")]
    internal static class NewRunReset { static void Prefix() => HeatRuntime.Reset(); }
}
