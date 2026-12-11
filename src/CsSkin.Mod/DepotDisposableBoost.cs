using HarmonyLib;

namespace CsSkin.Mod
{
    [HarmonyPatch(typeof(ToolDirectory), "CreateTurboBooster")]
    internal static class DepotDisposableBoost
    {
        internal static void Postfix(GameItem __result)
        {
            __result.onThisTargetItemFunc += OnUsed;
        }

        private static void OnUsed(GameItem tool, GameItem target) => DepotSharedShift.Prefix();
    }
}
