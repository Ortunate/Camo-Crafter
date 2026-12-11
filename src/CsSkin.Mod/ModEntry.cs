using System;
using System.Globalization;
using CsSkin.Core;
using HarmonyLib;

namespace CsSkin.Mod
{
    public sealed class ModEntry : IMod
    {
        internal const string Id="cs_skin", StateTag="cs_skin.state";
        internal static int Suppression;
        private static ModLog? log;
        private static int diagnosticCount;
        public void Init(ModManifest manifest) { log=new ModLog(manifest); Settings.Register(); }
        internal static void Diagnostic(string message) { if(Settings.Logging && diagnosticCount++<200) log?.Log("Allocation: "+message); }
        internal static void Log(string message) => log?.Log(message);
        internal static void Warning(string message) => log?.Warning(message);
        public void OnEnable() { WorkshopLanguage.Enable(); Settings.Enable(); SpriteRenderer.Enable(); HeatRuntime.Enable(); MarketPanel.Enable(); ModHook.OnCreateTooltipLate+=Tooltip; ModHook.OnGameLoadedInit+=SpriteRenderer.Clear; log?.Log("Core development build enabled; runtime validation pending."); }
        public void OnDisable() { WorkshopLanguage.Disable(); Settings.Disable(); MarketPanel.Disable(); HeatRuntime.Disable(); ModHook.OnCreateTooltipLate-=Tooltip; ModHook.OnGameLoadedInit-=SpriteRenderer.Clear; SpriteRenderer.Disable(); }
        internal static string Raw(GameItem item) => item.GetTagReadonly(StateTag)?.GetString() ?? "";
        internal static ItemSkinState? State(GameItem item) => ItemSkinState.Decode(Raw(item));
        private const string LuxuryOrigin="cs_skin.luxury_added";
        internal static void SyncLuxury(GameItem item)
        {
            bool added=item.GetTagReadonly(LuxuryOrigin)?.GetString()=="1";
            if(State(item)?.SkinId=="sapphire")
            {
                if(item.IsTag(TypeHelper.LUXURY_ITEM) || item.HaveType(TypeHelper.LUXURY_ITEM)) return;
                item.ModifyTag(LuxuryOrigin,t=>t.SetString("1"));
                item.SetGameItemType(TypeHelper.LUXURY_ITEM);
            }
            else if(added)
            {
                item.RemoveGameItemType(TypeHelper.LUXURY_ITEM);
                item.ModifyTag(LuxuryOrigin,t=>t.SetString(""));
            }
        }
        internal static void Write(GameItem item,string state)
        {
            item.ModifyTag(StateTag,tag=>
            {
                tag.SetString(state);
                // ModifyTag validates after this callback. Invalidate the sprite first,
                // so that validation resolves the newly written cosmetic state.
                item.SetSprite(item.spriteAtlasPath,item.spritePath);
            });
            SyncLuxury(item);
        }
        internal static void Assign(GameItem item)
        {
            if(!CoatingEligibility.TryPool(item,out var pool)) return;
            if(Suppression>0 || Raw(item)!="") { Diagnostic(item.identifier+" skipped: suppressed="+Suppression+", state="+Raw(item)); return; }
            string saved=ModHelper.GetModData(Id,"item_rng","");
            uint seed;
            if(!uint.TryParse(saved,NumberStyles.None,CultureInfo.InvariantCulture,out seed)) seed=0x6D2B79F5;
            var rng=new RandomStream(seed);
            var allocated=SkinAllocator.Allocate(pool,rng,Settings.Chance,HeatRuntime.Current,AcquisitionContext.CustomerDepth>0,Settings.Balance);
            var forced=SkinCatalog.Find(Settings.FixedSkin);
            if(allocated.SkinId!="" && forced!=null && forced.Pool==pool) allocated=new ItemSkinState(forced.Id,allocated.WearUnits,allocated.Seed);
            if(Settings.FixedSeed && allocated.SkinId!="") allocated=new ItemSkinState(allocated.SkinId,allocated.WearUnits,Settings.Seed);
            if(Settings.FixedWear && allocated.SkinId!="") allocated=new ItemSkinState(allocated.SkinId,Settings.Wear,allocated.Seed);
            Write(item,allocated.Encode());
            ModHelper.SetModData(Id,"item_rng",rng.State.ToString(CultureInfo.InvariantCulture));
            Diagnostic(item.identifier+" probability="+Settings.Chance+" result="+allocated.Encode());
        }
        private static void Tooltip(RichTextBuilder builder,GameItem item)
        {
            if(item==null)return;
            if(item.identifier==TradeCase.Id && TradeCase.Read(item) is TradeCase stock)
                builder.AddLine(stock.Label());
            if(item.identifier==ShelfJar.Id && ShelfJar.Read(item) is ShelfJar lot)
                builder.AddLine(MarketPanel.L("shelf_contents",lot.Serial,lot.Marks,lot.Cost,PaintDealer.Deposit));
            if(item.spritePath=="newspaper" && item.spriteAtlasPath=="Items/itematlas")
                builder.AddLine(MarketPanel.L(HandKit.ArtisanOpen?"book_newspaper_hint":"licence_news"));
            if(!CoatingEligibility.TryPool(item,out _)) return;
            var state=State(item); var skin=state==null?null:SkinCatalog.Find(state.SkinId);
            if(Settings.Details) builder.AddLine("[Camo Crafter · "+MarketPanel.L("section_development")+"] "+item.identifier+" | "+(Raw(item)==""?"UNASSIGNED":state==null?"INVALID":state.SkinId==""?"ROLLED_NONE":skin==null?"UNKNOWN_SKIN":state.Encode()));
            string name=ModHelper.GetLocalized(Id,skin==null?"none":"skin_"+skin.Id);
            if(skin!=null) name="<color=#"+skin.Color+">"+name+"</color> ("+ModHelper.GetLocalized(Id,"rarity_"+(int)skin.Rarity)+")";
            builder.AddLine(ModHelper.GetLocalized(Id,"finish",name));
            if (state!=null && state.Tint!=MeshTint.Standard && item.spritePath==MeshPalette.Sprite && item.spriteAtlasPath==MeshPalette.Atlas)
                builder.AddLine(MarketPanel.L(state.Tint==MeshTint.Dark ? "palette_dark" : "palette_light"));
            builder.AddLine(skin==null?ModHelper.GetLocalized(Id,"no_wear"):ModHelper.GetLocalized(Id,"wear",WearCalculator.Format(state!.WearUnits),ModHelper.GetLocalized(Id,"tier_"+WearCalculator.Tier(state.WearUnits))));
            if (item.spritePath == BoxCutterTreatment.SpriteName && item.spriteAtlasPath == BoxCutterTreatment.Atlas)
            {
                if (state?.SkinId == BoxCutterTreatment.Finish)
                    builder.AddLine(MarketPanel.L(state.RegisterBars ? "jig_pattern" : state.KeepStripe ? "kit_stripe" : "kit_full"));
                else if (skin==null) builder.AddLine(MarketPanel.L("kit_hint", WorkshopShortcut.Status));
            }
            else if(item.spritePath==StationPair.Mate && item.spriteAtlasPath==BoxCutterTreatment.Atlas && state?.RegisterBars==true)
                builder.AddLine(MarketPanel.L("jig_pattern"));
        }
    }
    [HarmonyPatch(typeof(SaveManager),"DecodeNodesInternal")]
    internal static class LoadGuard
    {
        static void Prefix(System.Collections.Generic.List<SaveItemNode> __0)
        {
            ModEntry.Suppression++;
            WorkshopOrderBook.RestoreIssuedArt(__0);
        }
        static void Postfix(GameItem __result)
        {
            if(__result==null) return;
            var items=__result.FindAllChildItems(); items.Add(__result);
            foreach(var item in items) if(CoatingEligibility.TryPool(item,out _))
            {
                if(ModEntry.Raw(item)=="") ModEntry.Write(item,new ItemSkinState("",0,0).Encode());
                else ModEntry.SyncLuxury(item);
            }
        }
        static Exception? Finalizer(Exception? __exception) { ModEntry.Suppression--; return __exception; }
    }
    [HarmonyPatch(typeof(GameItem),"GetSplitItem")]
    internal static class SplitGuard
    {
        static void Prefix() { ModEntry.Suppression++; }
        static void Postfix(GameItem __instance,GameItem __result) { if(__result!=null && ModEntry.Raw(__instance)!="") { Transactions.Inherit(__instance,__result); ModEntry.Write(__result,ModEntry.Raw(__instance)); } }
        static Exception? Finalizer(Exception? __exception) { ModEntry.Suppression--; return __exception; }
    }
    [HarmonyPatch(typeof(GameItem),"MayStack")]
    internal static class StackGuard
    {
        static void Postfix(GameItem __instance,GameItem __0,ref bool __result) { if(__result && __0!=null) __result=ModEntry.Raw(__instance)==ModEntry.Raw(__0); }
    }
    internal static class InventoryAllocation
    {
        internal static void Accepted(GameItem item,bool accepted)
        {
            if(accepted && item!=null && item.parentInventory!=null && !item.IsTag(GeneralHelper.DISPLAY_ONLY_TAG) && !item.isDebugMenu) ModEntry.Assign(item);
        }
    }
    [HarmonyPatch(typeof(GameItem),"AddParent",new[] {typeof(GraphNodeStorage)})]
    internal static class ParentAllocation
    {
        static void Postfix(GameItem __instance,bool __result) => InventoryAllocation.Accepted(__instance,__result);
    }
    [HarmonyPatch(typeof(GameCharacterRaidInventory),"UncheckedAccept",new[] {typeof(GameItem)})]
    internal static class RaidAllocation
    {
        static void Postfix(GameItem __0,bool __result) => InventoryAllocation.Accepted(__0,__result);
    }
    [HarmonyPatch(typeof(GameGridInventory),"UncheckedAccept",new[] {typeof(GameItem)})]
    internal static class GridAllocation
    {
        static void Postfix(GameItem __0,bool __result) => InventoryAllocation.Accepted(__0,__result);
    }
    [HarmonyPatch(typeof(GameGridScrollableInventory),"UncheckedAccept",new[] {typeof(GameItem)})]
    internal static class ScrollableAllocation
    {
        static void Postfix(GameItem __0,bool __result) => InventoryAllocation.Accepted(__0,__result);
    }
    [HarmonyPatch(typeof(GameSlotInventory),"UncheckedAccept",new[] {typeof(GameItem)})]
    internal static class SlotAllocation
    {
        static void Postfix(GameItem __0,bool __result) => InventoryAllocation.Accepted(__0,__result);
    }
}
