using UnityEngine;

namespace CsSkin.Mod
{
    internal static class WorkshopShortcut
    {
        private const string Setting = "market_key";
        private const string ToggleSetting = "market_key_enabled";
        private const string Reviewed = "cs_skin.market_key.f7_v2";
        private const string Migration = "cs_skin.market_key.f8_v1";
        internal const KeyCode Default = KeyCode.F7;
        private static ConfigEntry<KeyCode>? entry;
        private static ConfigEntry<bool>? enabled;

        private static KeyCode? previousDefault;
        internal static bool NeedsChoice => previousDefault.HasValue && previousDefault.Value==SavedKey;
        internal static KeyCode SavedKey => entry?.Value ?? Default;
        internal static KeyCode Key => NeedsChoice ? Default : SavedKey;
        internal static string Name(KeyCode key) => KeyBindHelper.KeyName(key);
        private static bool Enabled => enabled?.Value ?? true;
        internal static string Status => !Enabled ? MarketPanel.L("cfg_market_key_off") : Name(Key);
        internal static string Help() => MarketPanel.L("cfg_market_key_help",Status);
        internal static void Define(ModConfig config)
        {
            enabled = config.Define(ToggleSetting, true, "Camo Crafter",
                () => MarketPanel.L("cfg_market_key_enabled"), () => MarketPanel.L("cfg_market_key_toggle_help"), false);
            entry = config.DefineEnum(Setting, Default, "Camo Crafter",
                () => MarketPanel.L("cfg_market_key"), Help, false);
        }

        internal static void Enable()
        {
            // Old builds saved the current value but never recorded a deliberate choice of their own default.
            bool usedF8Default=PlayerPrefs.HasKey(Migration);
            previousDefault=PlayerPrefs.HasKey(Reviewed) ? (KeyCode?)null : (usedF8Default ? KeyCode.F8 : KeyCode.F6);
            if(!NeedsChoice && !PlayerPrefs.HasKey(Reviewed))
            {
                previousDefault=null;
                MarkReviewed();
            }
            ModHelper.AddGameOptionToggle(ModEntry.Id, ModHelper.OPTION_SECTION_KEYBIND, ToggleSetting,
                () => MarketPanel.L("cfg_market_key_enabled"), () => Enabled, value => enabled!.Set(value),
                () => MarketPanel.L("cfg_market_key_toggle_help"));
            ModHelper.AddGameOptionKeyBind(ModEntry.Id, ModHelper.OPTION_SECTION_KEYBIND, Setting,
                () => MarketPanel.L("cfg_market_key"), () => Key, value => { if (value != Key) Select(value); },
                Help);
        }

        internal static void Select(KeyCode value)
        {
            entry!.Set(value);
            previousDefault=null;
            MarkReviewed();
        }

        private static void MarkReviewed()
        {
            PlayerPrefs.SetInt(Reviewed,1);
            PlayerPrefs.Save();
        }

        internal static void Disable()
        {
            ModHelper.RemoveGameOption(ModEntry.Id, ToggleSetting);
            ModHelper.RemoveGameOption(ModEntry.Id, Setting);
        }

        internal static bool Pressed() => Enabled && Key != KeyCode.None && Input.GetKeyDown(Key) &&
            !KeyBindHelper.SuppressHotkeys && !StoreUIManager.IsAnyTyping() &&
            (GameOptionUIManager.Instance == null || !GameOptionUIManager.Instance.IsOpen);
    }
}
