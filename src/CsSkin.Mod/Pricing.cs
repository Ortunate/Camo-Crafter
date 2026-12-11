using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using CsSkin.Core;
using HarmonyLib;

namespace CsSkin.Mod
{
    internal static class Pricing
    {
        [ThreadStatic] internal static bool Bypass;
        [ThreadStatic] internal static bool OwnOnly;
        // Store settlement converts values to Int32; never let cosmetic premiums wrap that conversion.
        internal static long Cap(long value) => Math.Max(0,Math.Min(int.MaxValue,value));
        internal static bool Large(GameItem item)=>item.spritePath=="heavy_smg" || item.spritePath=="shotgun" || item.spritePath=="combat_machete" ||
            item.spritePath=="crowbar" || item.spritePath=="stun_baton";
        internal static long Adjust(long basis,GameItem item)
        {
            var state=ModEntry.State(item);
            if(Bypass || basis<0 || SkinCatalog.Find(state?.SkinId??"")==null)return basis;
            return Cap(Transactions.For(item).Evaluate(basis,state,Large(item)));
        }
    }
    [HarmonyPatch(typeof(GameItem),"GetItemMiscValue")]
    internal static class OwnValueScope
    {
        static void Prefix(ref bool __1) { if(Pricing.OwnOnly) __1=false; }
    }
    [HarmonyPatch(typeof(GameItem),"GetNegociatedValue")]
    internal static class SettlementPricing
    {
        static void Postfix(GameItem __instance,ref long __result)
        {
            if(Pricing.Bypass || __result<0 || SkinCatalog.Find(ModEntry.State(__instance)?.SkinId??"")==null) return;
            bool bypass=Pricing.Bypass, ownOnly=Pricing.OwnOnly;
            long own;
            Pricing.Bypass=true; Pricing.OwnOnly=true;
            try { own=__instance.GetNegociatedValue(); }
            finally { Pricing.Bypass=bypass; Pricing.OwnOnly=ownOnly; }
            long delta=Pricing.Adjust(own,__instance)-own;
            __result=Pricing.Cap(__result>long.MaxValue-Math.Max(0,delta)?long.MaxValue:__result+delta);
        }
    }
    [HarmonyPatch(typeof(GameItem),"GetCurrentValue")]
    internal static class CurrentPricing
    {
        static void Postfix(GameItem __instance,bool __0,bool __1,bool __2,bool __3,long __4,ref long __result)
        {
            if(Pricing.Bypass || SkinCatalog.Find(ModEntry.State(__instance)?.SkinId??"")==null) return;
            long own=__result;
            if(__1)
            {
                Pricing.Bypass=true;
                try { own=__instance.GetCurrentValue(__0,false,__2,__3,__4); }
                finally { Pricing.Bypass=false; }
            }
            long delta=Pricing.Adjust(own,__instance)-own;
            __result=Pricing.Cap(__result>long.MaxValue-Math.Max(0,delta)?long.MaxValue:__result+delta);
        }
    }
    [HarmonyPatch(typeof(GameItem),"ValueModifier")]
    internal static class TradePricing
    {
        static void Postfix(GameItem __0,ref long __result) { __result=Pricing.Adjust(__result,__0); }
    }
    [HarmonyPatch(typeof(GameItem),"GetRefreshedValue")]
    internal static class RefreshedPricing
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,System.Reflection.MethodBase original)
        {
            var code=instructions.ToList();
            var local=original.GetMethodBody()!.LocalVariables.Single(v=>v.LocalType==typeof(GameItem));
            // 1.0.1 composes the unit value through the per-item wrapper before
            // applying the safety clamp and adding the next child to the total.
            var legacy=AccessTools.Method(typeof(GameItem),"ComposeStagedValue");
            var current=AccessTools.Method(typeof(GameItem),"ComposeItemValue");
            bool IsUnitValue(CodeInstruction c) =>
                legacy!=null && c.Calls(legacy) || current!=null && c.Calls(current);
            if(code.Count(IsUnitValue)!=1) throw new InvalidOperationException("Unsupported refreshed-price method layout.");
            foreach(var instruction in code)
            {
                yield return instruction;
                if(IsUnitValue(instruction)) { yield return new CodeInstruction(OpCodes.Ldloc,local.LocalIndex); yield return new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(Pricing),"Adjust")); }
            }
        }
    }
}
