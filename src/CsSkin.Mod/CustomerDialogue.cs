using System.Collections.Generic;
using System.Globalization;
using CsSkin.Core;

namespace CsSkin.Mod
{
    internal static class CustomerDialogue
    {
        // Ordinary weapon traders only. Story and service clients never enter this path.
        private static readonly HashSet<string> ordinary=new HashSet<string>
        {
            "scavenger","selfDefenseEnthusiast","privateSecurityContractor",
            "ll_gun_buyer","merc_gun_buyer","ul_gun_buyer",
            "ll_gun_seller","merc_gun_seller","ul_gun_seller"
        };
        private static StoreClientInstance? visit;
        private static bool attempted;
        internal static void Reset() { visit=null; attempted=false; }
        internal static void TrySpeak(GameItem item,bool seller)
        {
            if(!HeatRuntime.Ready || !PlayerStore.HasInstance || ModEntry.Suppression>0) return;
            var current=PlayerStore.Instance.currentClientInstance;
            if(!ReferenceEquals(current,visit)) { visit=current; attempted=false; }
            if(current==null || attempted || item==null) return;
            var client=current.GetClientBlueprint();
            var state=ModEntry.State(item);
            if(client==null || !ordinary.Contains(client.identifier) || state==null || SkinCatalog.Find(state.SkinId)==null) return;
            var ui=DialogUIManager.Instance;
            if(ui==null || ui.isConversationActiveFlag>0 || ui.currentDialog!=null && !ui.IsCurrentDialogEnd()) return;
            attempted=true;
            uint seed;
            if(!uint.TryParse(ModHelper.GetModData(ModEntry.Id,"dialogue_rng",""),NumberStyles.None,CultureInfo.InvariantCulture,out seed)) seed=0xC8013EA4u;
            var rng=new RandomStream(seed);
            var key=DialogueSelector.Choose(state,seller,Transactions.For(item).Heat,rng,Settings.DialogueChance);
            ModHelper.SetModData(ModEntry.Id,"dialogue_rng",rng.State.ToString(CultureInfo.InvariantCulture));
            if(key==null) return;
            var line=new Dialogue().SetText(client.displayName,MarketPanel.L(key,MarketPanel.L("skin_"+state.SkinId)));
            line.priority=0;
            ui.StartDialogue(line,false);
        }
    }
}
