using HarmonyLib;

namespace CsSkin.Mod
{
    internal static class MarketPanel
    {
        internal static string L(string key,params object[] args) => ModHelper.GetLocalized(ModEntry.Id,key,args).Replace("\\n","\n");
        internal static void Enable()
        {
            WorkshopShortcut.Enable();
            WorkshopOrderBook.Enable();
            WorkshopVisitors.Enable();
            ModHook.OnGameLoadedLate+=HandKit.SyncLicencePrice;
            ModHook.OnGameLoadedLate+=WorkshopOrderBook.RetryDelivery;
            if(PlayerStore.HasInstance) HandKit.RegisterArtisan();
            ModHook.OnGameLoadedEarly+=HandKit.RegisterArtisan;
            ModHook.OnGameLoadedInit+=HandKit.Close;
            ModHook.OnGameLoadedInit+=HandKit.ClosePapers;
            ModHook.OnWakingUpLate+=HandKit.Close;
            ModHook.OnShutterOpenedLate+=HandKit.Invite;
            ModHook.OnGoingSleepEarly+=HandKit.SettleDepotAtSleep;
            ModHook.OnGameLoadedLate+=HandKit.RecoverTicket;
            ModHook.OnNewGameStarted+=StartShop;
        }
        internal static void RefreshDebugMenu()
        {
            ModHelper.RemoveDebugFunctions(ModEntry.Id);
            ModHelper.AddDebugFunction(ModEntry.Id,ModHelper.DEBUG_CATEGORY_SPECIAL,L("workshop_title"),HandKit.ToggleWorkshop);
            ModHelper.AddDebugFunction(ModEntry.Id,ModHelper.DEBUG_CATEGORY_SPECIAL,L("debug_pool_rise"),()=>HeatRuntime.Force(true,true));
            ModHelper.AddDebugFunction(ModEntry.Id,ModHelper.DEBUG_CATEGORY_SPECIAL,L("debug_pool_fall"),()=>HeatRuntime.Force(true,false));
            ModHelper.AddDebugFunction(ModEntry.Id,ModHelper.DEBUG_CATEGORY_SPECIAL,L("debug_finish_rise"),()=>HeatRuntime.Force(false,true));
            ModHelper.AddDebugFunction(ModEntry.Id,ModHelper.DEBUG_CATEGORY_SPECIAL,L("debug_finish_fall"),()=>HeatRuntime.Force(false,false));
        }
        internal static void Disable()
        {
            WorkshopShortcut.Disable();
            WorkshopOrderBook.Disable();
            WorkshopVisitors.Disable();
            ModHook.OnGameLoadedLate-=HandKit.SyncLicencePrice;
            ModHook.OnGameLoadedLate-=WorkshopOrderBook.RetryDelivery;
            ModHelper.RemoveNetworkUpgrades(ModEntry.Id);
            ModHook.OnGameLoadedEarly-=HandKit.RegisterArtisan;
            ModHook.OnGameLoadedInit-=HandKit.Close;
            ModHook.OnGameLoadedInit-=HandKit.ClosePapers;
            ModHook.OnWakingUpLate-=HandKit.Close;
            ModHook.OnShutterOpenedLate-=HandKit.Invite;
            ModHook.OnGoingSleepEarly-=HandKit.SettleDepotAtSleep;
            ModHook.OnGameLoadedLate-=HandKit.RecoverTicket;
            ModHook.OnNewGameStarted-=StartShop;
            HandKit.Close();
            HandKit.ClosePapers();
            ModHelper.RemoveDebugFunctions(ModEntry.Id);
        }
        private static void StartShop(string id)
        {
            HandKit.Close();
            HandKit.ClosePapers();
            WorkshopOrderBook.ResetDelivery(id);
            HandKit.RegisterArtisan();
        }
        internal static void Tick()
        {
            HandKit.CheckPaperVisitors();
            HandKit.CheckOpening();
            PaintPhone.Tick();
            WorkshopOrderBook.Tick();
            HandKit.CheckMixerDelivery();
            HandKit.CheckStandingLine();
            WorkshopVisitors.CheckCasePickup();
            HandKit.RefreshBusinessDesks(frame:true);
            if(HeatRuntime.Ready && WorkshopShortcut.Pressed()) WorkshopOrderBook.Shortcut();
        }
    }
    [HarmonyPatch(typeof(CustomUIManager),"Update")]
    internal static class MarketInput { static void Postfix() => MarketPanel.Tick(); }
}
