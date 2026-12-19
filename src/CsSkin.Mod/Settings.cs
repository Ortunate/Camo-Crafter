using System;
using CsSkin.Core;

namespace CsSkin.Mod
{
    internal static class Settings
    {
        private static readonly ConfigEntry<int>[] skinWeights=new ConfigEntry<int>[9];
        private static readonly ConfigEntry<int>[] rarityMultipliers=new ConfigEntry<int>[6];
        private static readonly ConfigEntry<int>[] wearWeights=new ConfigEntry<int>[5];
        private static readonly ConfigEntry<int>[] wearDiscounts=new ConfigEntry<int>[4];
        private static ConfigEntry<int>? studioWeight,cycleDays,broadChance,positiveChance;
        internal static BalanceProfile Balance { get; private set; }=BalanceProfile.Default;
        internal static int CycleDays { get; private set; }=3;
        internal static int BroadChance { get; private set; }=60;
        internal static int PositiveChance { get; private set; }=50;
        internal static bool Invalid { get; private set; }
        private static int activeChance=40;
        private static decimal activeBaseShare=.7m;
        internal static void Enable() { ModHook.OnModConfigApplied+=Apply; Apply(ModEntry.Id); }
        internal static void Disable() { ModHook.OnModConfigApplied-=Apply; }
        private static void Apply(string id)
        {
            if(id!=ModEntry.Id) return;
            try
            {
                int[] skins=new int[9],wear=new int[5]; decimal[] rarities=new decimal[6],discounts=new decimal[5];
                for(int i=0;i<9;i++) skins[i]=skinWeights[i].Value;
                for(int i=0;i<6;i++) rarities[i]=rarityMultipliers[i].Value/100m;
                for(int i=0;i<5;i++) wear[i]=wearWeights[i].Value;
                for(int i=1;i<5;i++) discounts[i]=wearDiscounts[i-1].Value/100m;
                var next=new BalanceProfile(skins,rarities,wear,discounts,studioWeight!.Value);
                int days=cycleDays!.Value,broad=broadChance!.Value,positive=positiveChance!.Value;
                if(days<1 || days>365 || broad<0 || broad>100 || positive<0 || positive>100 || chance!.Value<0 || chance.Value>100 || baseShare!.Value<0 || baseShare.Value>100) throw new ArgumentException("Invalid probability, cycle duration or price share.");
                Balance=next; CycleDays=days; BroadChance=broad; PositiveChance=positive;
                activeChance=chance.Value; activeBaseShare=baseShare.Value/100m; Invalid=false;
            }
            catch(ArgumentException ex) { Invalid=true; ModEntry.Warning("Configuration rejected; retaining last valid balance: "+ex.Message); }
        }
        private static ConfigEntry<int>? cacheMegabytes;
        internal static int CacheMegabytes => System.Math.Max(8,System.Math.Min(128,cacheMegabytes?.Value??128));
        private static ConfigEntry<int>? dialogueChance;
        internal static int DialogueChance => System.Math.Max(0,System.Math.Min(100,dialogueChance?.Value??25));
        private static ConfigEntry<int>? baseShare;
        private static ConfigEntry<string>? fixedSkin;
        private static ConfigEntry<bool>? fixedSeed;
        private static ConfigEntry<int>? seed;
        internal static decimal BaseShare => activeBaseShare;
        internal static string FixedSkin => fixedSkin?.Value??"random";
        internal static bool FixedSeed => fixedSeed?.Value??false;
        internal static uint Seed => (uint)System.Math.Max(0,seed?.Value??1);
        private static ConfigEntry<int>? chance;
        private static ConfigEntry<bool>? logging;
        private static ConfigEntry<bool>? details;
        private static ConfigEntry<bool>? fixedWear;
        private static ConfigEntry<int>? wear;
        internal static int Chance => activeChance;
        internal static bool Logging => logging?.Value ?? false;
        internal static bool Details => details?.Value ?? false;
        internal static bool FixedWear => fixedWear?.Value ?? false;
        internal static int Wear => wear?.Value ?? 0;
        private static string L(string key) => ModHelper.GetLocalized(ModEntry.Id,key);
        internal static readonly string[] FinishChoices=new[]{"random","rust","fade","sapphire","mesh","elite","redline","sand","navy","nitro"};
        internal static void Register()
        {
            var config=ModHelper.GetConfig(ModEntry.Id);
            cycleDays=config.Define("heat_cycle_days",3,"Market",()=>L("cfg_cycle_days"),1,365,()=>L("cfg_next_cycle"),false);
            broadChance=config.Define("heat_broad_probability",60,"Market",()=>L("cfg_broad"),0,100,()=>L("cfg_next_cycle"),false);
            positiveChance=config.Define("heat_positive_probability",50,"Market",()=>L("cfg_positive"),0,100,()=>L("cfg_next_cycle"),false);
            for(int i=0;i<9;i++)
            {
                var skin=SkinCatalog.All[i];
                skinWeights[i]=config.Define("weight_"+skin.Id,skin.Weight,"Finish weights",()=>ModHelper.GetLocalized(ModEntry.Id,"cfg_weight",L("skin_"+skin.Id)),0,1000000,()=>L(Invalid?"cfg_invalid":"cfg_weights_help"),false);
            }
            studioWeight=config.Define("weight_studio",1,"Finish weights",()=>L("cfg_studio_weight"),0,1000000,()=>L("cfg_weights_help"),false);
            int[] multipliers={125,150,180,240,320,450};
            for(int i=0;i<6;i++)
            {
                int tier=i;
                rarityMultipliers[i]=config.Define("rarity_multiplier_"+i,multipliers[i],"Pricing",()=>ModHelper.GetLocalized(ModEntry.Id,"cfg_multiplier",L("rarity_"+tier)),0,100000,()=>L("cfg_next_trade"),false);
            }
            int[] weights={10,25,40,15,10},discounts={10,25,40,60};
            for(int i=0;i<5;i++)
            {
                int tier=i;
                wearWeights[i]=config.Define("wear_weight_"+i,weights[i],"Wear",()=>ModHelper.GetLocalized(ModEntry.Id,"cfg_weight",L("tier_"+tier)),0,1000000,()=>L(Invalid?"cfg_invalid":"cfg_weights_help"),false);
                if(i>0) wearDiscounts[i-1]=config.Define("wear_discount_"+i,discounts[i-1],"Wear",()=>ModHelper.GetLocalized(ModEntry.Id,"cfg_discount",L("tier_"+tier)),0,100,()=>L("cfg_discounts_help"),false);
            }
            cacheMegabytes=config.Define("cache_megabytes",128,"Camo Crafter",()=>L("cfg_cache"),8,128,()=>L("cfg_cache_help"),false);
            dialogueChance=config.Define("dialogue_probability",25,"Camo Crafter",()=>L("cfg_dialogue"),0,100,()=>L("cfg_dialogue_help"),false);
            baseShare=config.Define("base_share_percent",70,"Camo Crafter",()=>L("cfg_base_share"),0,100,()=>L("cfg_next_trade"),false);
            WorkshopShortcut.Define(config);
            fixedSkin=config.Define("debug_skin","random","Development",()=>L("cfg_skin"),FinishChoices,()=>L("cfg_skin_help"),false);
            fixedSeed=config.Define("debug_fixed_seed",false,"Development",()=>L("cfg_fixed_seed"),()=>L("cfg_new_only"),false);
            seed=config.Define("debug_seed",1,"Development",()=>L("cfg_seed"),0,int.MaxValue,()=>L("cfg_new_only"),false);
            chance=config.Define("skin_probability",40,"Camo Crafter",()=>L("cfg_chance"),0,100,()=>L("cfg_new_only"),false);
            logging=config.Define("debug_logging",false,"Development",()=>L("cfg_logging"),()=>L("cfg_logging_help"),false);
            details=config.Define("debug_tooltip",false,"Development",()=>L("cfg_details"),()=>L("cfg_details_help"),false);
            fixedWear=config.Define("debug_fixed_wear",false,"Development",()=>L("cfg_fixed"),()=>L("cfg_new_only"),false);
            wear=config.Define("debug_wear_units",0,"Development",()=>L("cfg_wear"),0,10000,()=>L("cfg_new_only"),false);
        }
    }
}
