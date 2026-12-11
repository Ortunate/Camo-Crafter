using System;
using System.Collections.Generic;
using System.Linq;
using CsSkin.Core;
using HarmonyLib;

namespace CsSkin.Mod
{
    internal static class Transactions
    {
        private static readonly Dictionary<GameItem,(GameItem Owner,PricingContext Price)> quotes=new Dictionary<GameItem,(GameItem Owner,PricingContext Price)>();
        private static StoreClientInstance? customer;
        private static void CheckCustomer()
        {
            var now=PlayerStore.HasInstance?PlayerStore.Instance.currentClientInstance:null;
            if(!ReferenceEquals(now,customer)) { quotes.Clear(); customer=now; }
        }
        internal static void Clear() { quotes.Clear(); customer=null; CustomerDialogue.Reset(); }
        internal static bool IsQuoted(GameItem item) { CheckCustomer(); return quotes.ContainsKey(item); }
        internal static void Begin(GameItem item)
        {
            CheckCustomer();
            if(item==null || customer==null || ModEntry.Suppression>0) return;
            var quote=Find(item) ?? (item,HeatRuntime.Capture());
            quotes[item]=quote;
            foreach(var child in item.FindAllChildItems()) if(!quotes.ContainsKey(child)) quotes[child]=quote;
        }
        private static (GameItem Owner,PricingContext Price)? Find(GameItem item)
        {
            if(quotes.Count==0)return null;
            if(quotes.TryGetValue(item,out var found))return found;
            var visited=new HashSet<GameItem>();
            var parent=item.parentInventory?.GetParentItem();
            while(parent!=null && visited.Add(parent))
            {
                if(quotes.TryGetValue(parent,out found))return found;
                parent=parent.parentInventory?.GetParentItem();
            }
            return null;
        }
        internal static PricingContext For(GameItem item)
        {
            CheckCustomer();
            return Find(item)?.Price ?? HeatRuntime.Capture();
        }
        internal static void Inherit(GameItem source,GameItem result)
        {
            CheckCustomer();
            var quote=Find(source);
            if(quote.HasValue)quotes[result]=quote.Value;
        }
        internal static void Release(GameItem item)
        {
            if(item==null || quotes.Count==0)return;
            // A split may already be outside the quoted container when the counter releases it.
            if(quotes.TryGetValue(item,out var quote) && ReferenceEquals(quote.Owner,item))
                foreach(var key in quotes.Where(pair=>ReferenceEquals(pair.Value.Owner,item)).Select(pair=>pair.Key).ToArray())
                    quotes.Remove(key);
            quotes.Remove(item);
            foreach(var child in item.FindAllChildItems())quotes.Remove(child);
        }
    }
    [HarmonyPatch(typeof(PlayerStore),"PlacedItemForBuying")]
    internal static class BuyingQuote { static void Prefix(GameItem __0) => Transactions.Begin(__0); static void Postfix(GameItem __0) => CustomerDialogue.TrySpeak(__0,true); }
    [HarmonyPatch(typeof(PlayerStore),"PlacedItemForSelling")]
    internal static class SellingQuote { static void Prefix(GameItem __0) => Transactions.Begin(__0); static void Postfix(GameItem __0) => CustomerDialogue.TrySpeak(__0,false); }
    [HarmonyPatch(typeof(PlayerStore),"AddedItemToClientArea")]
    internal static class CounterQuote { static void Prefix(GameItem __0) => Transactions.Begin(__0); }
    [HarmonyPatch(typeof(PlayerStore),"RemovedItemToClientArea")]
    internal static class CounterRelease { static void Postfix(GameItem __0) => Transactions.Release(__0); }
    [HarmonyPatch(typeof(PlayerStore),"BuyItem")]
    internal static class BuySettlement
    {
        static void Prefix(GameItem __0) => Transactions.Begin(__0);
        static void Postfix(GameItem __0) { CustomerDialogue.TrySpeak(__0,true); Transactions.Release(__0); }
    }
    [HarmonyPatch(typeof(PlayerStore),"SellItem")]
    internal static class SellSettlement
    {
        static void Prefix(GameItem __0) => Transactions.Begin(__0);
        static void Postfix(GameItem __0) { CustomerDialogue.TrySpeak(__0,false); Transactions.Release(__0); }
    }
    [HarmonyPatch(typeof(PlayerStore),"DismissCurrentClient")]
    internal static class DismissQuotes { static void Postfix() => Transactions.Clear(); }
    [HarmonyPatch(typeof(GameItemElement),"Destroy")]
    internal static class DestroyQuote { static void Prefix(GameItem __instance) { Transactions.Release(__instance); SpriteRenderer.Release(__instance); } }

    internal static class AcquisitionContext
    {
        [ThreadStatic] internal static int CustomerDepth;
        internal static int Enter(PlayerStore store,bool owned)
        {
            int previous=CustomerDepth;
            // The explicit supply API and its ownership argument establish provenance.
            // Merely having a customer present is not enough.
            if(!owned && store.currentClientInstance!=null && ModEntry.Suppression==0) CustomerDepth++;
            return previous;
        }
    }
    [HarmonyPatch(typeof(PlayerStore),"TryAddDirectSellingItemToTable",new[]{typeof(string),typeof(bool),typeof(bool),typeof(bool),typeof(int)})]
    internal static class CustomerSupplyById
    {
        static void Prefix(PlayerStore __instance,bool __1,out int __state) => __state=AcquisitionContext.Enter(__instance,__1);
        static Exception? Finalizer(int __state,Exception? __exception) { AcquisitionContext.CustomerDepth=__state; return __exception; }
    }
    [HarmonyPatch(typeof(PlayerStore),"TryAddDirectSellingItemToTable",new[]{typeof(GameItem),typeof(bool),typeof(bool),typeof(bool),typeof(int)})]
    internal static class CustomerSupplyByItem
    {
        static void Prefix(PlayerStore __instance,bool __1,out int __state) => __state=AcquisitionContext.Enter(__instance,__1);
        static Exception? Finalizer(int __state,Exception? __exception) { AcquisitionContext.CustomerDepth=__state; return __exception; }
    }
}
