using HarmonyLib;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace CsSkin.Mod
{
    internal static class WorkshopLanguage
    {
        private static LoadedMod? owner;

        internal static void Enable()
        {
            ModHook.OnModAssetsLoaded+=AssetsLoaded;
            LocalizationSettings.SelectedLocaleChanged+=LocaleChanged;
            var loaded=ModLoader.Mods.Find(mod=>mod.Manifest.ID==ModEntry.Id);
            if(loaded!=null)AssetsLoaded(loaded);
        }

        internal static void Disable()
        {
            ModHook.OnModAssetsLoaded-=AssetsLoaded;
            LocalizationSettings.SelectedLocaleChanged-=LocaleChanged;
            owner=null;
        }

        private static void AssetsLoaded(LoadedMod mod)
        {
            if(mod.Manifest.ID!=ModEntry.Id || !mod.Localization.ContainsKey("en"))return;
            owner=mod;
            RefreshMenuText();
        }

        private static void LocaleChanged(Locale _)
        {
            RefreshMenuText();
            WorkshopOrderBook.RetryDelivery();
        }

        private static void RefreshMenuText()
        {
            if(owner==null)return;
            owner.Manifest.Description=MarketPanel.L("mod_description");
            MarketPanel.RefreshDebugMenu();
        }
    }

    [HarmonyPatch(typeof(ModConfigWindow),nameof(ModConfigWindow.Open))]
    internal static class WorkshopConfigHeadings
    {
        // The native window uses the section string both as a lookup ID and as its caption.
        // Keep the ID so configuration grouping and saved entries survive a language switch.
        private static void Postfix(LoadedMod __0,CustomUIWindow __result)
        {
            if(__0.Manifest.ID!=ModEntry.Id || __result==null)return;
            void Set(string section,string key)=>__result.Get("section_"+section)?.SetText(MarketPanel.L(key));
            Set("Market","section_market");
            Set("Finish weights","section_weights");
            Set("Pricing","section_pricing");
            Set("Wear","section_wear");
            Set("Development","section_development");
            var choices=__result.Get("debug_skin");
            if(choices!=null)
            {
                int selected=choices.GetIndex();
                choices.SetOptions(System.Array.ConvertAll(Settings.FinishChoices,
                    id=>MarketPanel.L(id=="random"?"cfg_random":"skin_"+id)));
                choices.SetIndex(selected,false);
            }
        }
    }
}
