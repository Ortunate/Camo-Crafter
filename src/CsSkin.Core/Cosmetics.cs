using System;
using System.Globalization;
using System.Linq;

namespace CsSkin.Core
{
    public enum Pool { Melee, Firearm, Other }
    public sealed class Skin
    {
        public string Id { get; }
        public Pool Pool { get; }
        public int Weight { get; }
        public decimal Multiplier { get; }
        public string Color { get; }
        public Rarity Rarity { get; }
        public Skin(string id, Pool pool, int weight, decimal multiplier, string color, Rarity rarity)
        { Id=id; Pool=pool; Weight=weight; Multiplier=multiplier; Color=color; Rarity=rarity; }
    }
    public static class SkinCatalog
    {
        // The nine individually configurable entries also define the legacy event sequence.
        public static readonly Skin[] All = {
            new Skin("rust",Pool.Melee,65,3.15m,"EB4B4B",Rarity.Covert),new Skin("fade",Pool.Melee,30,4.5m,"EB4B4B",Rarity.Covert),new Skin("sapphire",Pool.Melee,5,6.75m,"EB4B4B",Rarity.Covert),
            new Skin("mesh",Pool.Firearm,55,1.5m,"5E98D9",Rarity.Industrial),new Skin("elite",Pool.Firearm,35,1.8m,"4B69FF",Rarity.MilSpec),new Skin("redline",Pool.Firearm,10,3.2m,"D32CE6",Rarity.Classified),
            new Skin("sand",Pool.Other,60,1.25m,"B0C3D9",Rarity.Consumer),new Skin("navy",Pool.Other,30,1.8m,"4B69FF",Rarity.MilSpec),new Skin("nitro",Pool.Other,10,2.4m,"8847FF",Rarity.Restricted) };
        public static readonly Skin[] Studio = {
            new Skin("iron_amber", Pool.Melee, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("iron_juniper", Pool.Firearm, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("iron_nacre", Pool.Melee, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("iron_rose", Pool.Other, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("iron_ochre", Pool.Firearm, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("iron_lagoon", Pool.Firearm, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("iron_plum", Pool.Other, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("iron_ice", Pool.Melee, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("cer_salt", Pool.Other, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("cer_coral", Pool.Other, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("cer_celadon", Pool.Melee, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("cer_cobalt", Pool.Firearm, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("cer_honey", Pool.Other, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("cer_lilac", Pool.Melee, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("cer_ink", Pool.Firearm, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("cer_tea", Pool.Other, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("grid_cinder", Pool.Firearm, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("grid_moss", Pool.Melee, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("grid_drift", Pool.Firearm, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("grid_fog", Pool.Other, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("grid_lichen", Pool.Melee, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("grid_tide", Pool.Firearm, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("grid_brick", Pool.Other, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("grid_ash", Pool.Firearm, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("sig_beacon", Pool.Firearm, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("sig_metro", Pool.Other, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("sig_sonar", Pool.Other, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("sig_lime", Pool.Melee, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("sig_magenta", Pool.Firearm, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("sig_clay", Pool.Firearm, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("sig_ivory", Pool.Melee, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("sig_arctic", Pool.Melee, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("lam_onion", Pool.Melee, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("lam_tidewood", Pool.Melee, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("lam_chipboard", Pool.Other, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("lam_vinyl", Pool.Firearm, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("lam_fault", Pool.Melee, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("lam_spar", Pool.Firearm, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("lam_candy", Pool.Melee, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("lam_rings", Pool.Other, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("topo_crater", Pool.Other, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("topo_peaks", Pool.Firearm, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("topo_gully", Pool.Melee, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("topo_shelf", Pool.Other, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("topo_delta", Pool.Melee, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("topo_rift", Pool.Other, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("topo_eye", Pool.Firearm, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("topo_grid", Pool.Other, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("st_harbor_hook", Pool.Firearm, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("st_broken_span", Pool.Melee, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("st_oxygen_valve", Pool.Other, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("st_blind_port", Pool.Other, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("st_moon_stencil", Pool.Firearm, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("st_missing_piece", Pool.Melee, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("st_rivet_rows", Pool.Other, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("st_departure", Pool.Firearm, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("in_peacock_eye", Pool.Other, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("in_sea_glass", Pool.Melee, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("in_brass_bough", Pool.Firearm, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("in_old_board", Pool.Firearm, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("in_corona", Pool.Other, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("in_pearl_chain", Pool.Melee, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("in_charm", Pool.Melee, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("in_bright_window", Pool.Firearm, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("organic_permafrost", Pool.Melee, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("organic_reed", Pool.Other, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("organic_tiger_tide", Pool.Firearm, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("organic_salt_lake", Pool.Melee, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("organic_scree", Pool.Other, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("organic_shed_scale", Pool.Melee, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("organic_canopy_shade", Pool.Firearm, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("organic_spore", Pool.Other, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("industrial_thermal_tile", Pool.Firearm, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("industrial_harness", Pool.Firearm, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("industrial_radiator", Pool.Other, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("industrial_weld_bead", Pool.Melee, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("industrial_beacon_windows", Pool.Other, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("industrial_folded_sail", Pool.Firearm, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("industrial_orbit_rings", Pool.Other, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("industrial_honeycomb_core", Pool.Melee, 1, 1.8m, "4B69FF", Rarity.MilSpec),
            new Skin("daily_soda", Pool.Other, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("daily_apron", Pool.Melee, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("daily_vine", Pool.Melee, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("daily_cloth", Pool.Firearm, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("daily_vinyl", Pool.Other, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("daily_stitch", Pool.Melee, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("daily_pinwheel", Pool.Firearm, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("daily_ticket", Pool.Melee, 1, 1.5m, "5E98D9", Rarity.Industrial),
            new Skin("scene_dock", Pool.Firearm, 1, 2.4m, "8847FF", Rarity.Restricted),
            new Skin("scene_eclipse", Pool.Other, 1, 2.4m, "8847FF", Rarity.Restricted),
            new Skin("scene_night", Pool.Melee, 1, 2.4m, "8847FF", Rarity.Restricted),
            new Skin("scene_whale", Pool.Firearm, 1, 2.4m, "8847FF", Rarity.Restricted),
            new Skin("scene_lighthouse", Pool.Other, 1, 2.4m, "8847FF", Rarity.Restricted),
            new Skin("scene_bottle", Pool.Firearm, 1, 2.4m, "8847FF", Rarity.Restricted),
            new Skin("scene_drift", Pool.Melee, 1, 2.4m, "8847FF", Rarity.Restricted),
            new Skin("scene_train", Pool.Other, 1, 2.4m, "8847FF", Rarity.Restricted),
        };
        internal static readonly Skin[] Natural = All.Concat(Studio).ToArray();
        private static readonly System.Collections.Generic.Dictionary<string,Skin> Lookup = Natural.ToDictionary(s=>s.Id, StringComparer.Ordinal);
        // Workshop swatches are obtainable by application only. Keep the loot weights and pool indices stable.
        private static readonly Skin Teal = new Skin(BoxCutterTreatment.Finish, Pool.Melee, 0, 1.25m, "B0C3D9", Rarity.Consumer);
        public static Skin? Find(string id) => id == Teal.Id ? Teal : id!=null && Lookup.TryGetValue(id,out var found) ? found : null;
    }
    public sealed class ItemSkinState
    {
        public string SkinId { get; }
        public int WearUnits { get; }
        public uint Seed { get; }
        public bool KeepStripe { get; }
        public string? OldPatch { get; }
        public MeshTint Tint { get; }
        public bool RegisterBars { get; }
        private ItemSkinState(int wear, uint seed) : this(BoxCutterTreatment.Finish,wear,seed) { RegisterBars=true; }
        public static ItemSkinState RegisteredTeal(int wear, uint seed) => new ItemSkinState(wear,seed);
        private ItemSkinState(MeshTint tint, int wear, uint seed) : this("mesh",wear,seed) { Tint=tint; }
        public static ItemSkinState TintedMesh(MeshTint tint, int wear, uint seed)
        {
            if (tint != MeshTint.Dark && tint != MeshTint.Light) throw new ArgumentOutOfRangeException(nameof(tint));
            return new ItemSkinState(tint,wear,seed);
        }
        public ItemSkinState WithCrowbarPatch(string patch)
        {
            if (SkinId != BoxCutterTreatment.Finish || !CrowbarRestoration.Valid(patch))
                throw new ArgumentException("Invalid crowbar restoration.");
            return new ItemSkinState(this, patch);
        }
        private ItemSkinState(ItemSkinState coat, string patch)
            : this(coat.SkinId, coat.WearUnits, coat.Seed, patch != CrowbarRestoration.Uniform)
        { OldPatch = patch; }
        public ItemSkinState(string skinId, int wearUnits, uint seed, bool keepStripe = false)
        { if(wearUnits<0 || wearUnits>10000) throw new ArgumentOutOfRangeException(nameof(wearUnits)); SkinId=skinId; WearUnits=wearUnits; Seed=seed; KeepStripe=keepStripe && skinId==BoxCutterTreatment.Finish; }
        public string Encode()
        {
            string values = string.Join("|", SkinId, WearUnits.ToString(CultureInfo.InvariantCulture), Seed.ToString(CultureInfo.InvariantCulture));
            if (OldPatch != null) return "3|" + values + "|" + OldPatch;
            if (Tint != MeshTint.Standard) return "4|" + values + (Tint == MeshTint.Dark ? "|d" : "|l");
            if (RegisterBars) return "5|" + values + "|bars";
            return SkinId == BoxCutterTreatment.Finish ? "2|" + values + (KeepStripe ? "|1" : "|0") : "1|" + values;
        }
        public static ItemSkinState? Decode(string text)
        {
            var p=text.Split('|');
            bool hand = p.Length == 5 && p[0] == "2" && p[1] == BoxCutterTreatment.Finish && (p[4] == "0" || p[4] == "1");
            bool patched = p.Length == 5 && p[0] == "3" && p[1] == BoxCutterTreatment.Finish && CrowbarRestoration.Valid(p[4]);
            bool tint = p.Length == 5 && p[0]=="4" && p[1]=="mesh" && (p[4]=="d" || p[4]=="l");
            bool bars = p.Length==5 && p[0]=="5" && p[1]==BoxCutterTreatment.Finish && p[4]=="bars";
            if(!bars && !tint && !patched && !hand && (p.Length!=4 || p[0]!="1")) return null;
            if(!int.TryParse(p[2],NumberStyles.None,CultureInfo.InvariantCulture,out var w) || w<0 || w>10000 || !uint.TryParse(p[3],NumberStyles.None,CultureInfo.InvariantCulture,out var seed)) return null;
            if (tint) return TintedMesh(p[4]=="d" ? MeshTint.Dark : MeshTint.Light,w,seed);
            if (bars) return RegisteredTeal(w,seed);
            var coat = new ItemSkinState(p[1],w,seed,hand && p[4]=="1");
            return patched ? coat.WithCrowbarPatch(p[4]) : coat;
        }
    }
    public sealed class RandomStream
    {
        public uint State { get; private set; }
        public RandomStream(uint state) { State=state==0?0x6D2B79F5u:state; }
        public uint Next() { uint x=State; x^=x<<13; x^=x>>17; x^=x<<5; return State=x; }
        public int Below(int bound)
        {
            if(bound<=0) throw new ArgumentOutOfRangeException(nameof(bound));
            uint limit=uint.MaxValue-uint.MaxValue%(uint)bound, x;
            do { x=Next(); } while(x>=limit);
            return (int)(x%(uint)bound);
        }
    }
    public static class WearCalculator
    {
        public static readonly int[] Bounds={0,700,1500,3800,4500,10001};
        public static int Tier(int w) { if(w<0 || w>10000) throw new ArgumentOutOfRangeException(nameof(w)); for(int i=0;i<5;i++) if(w<Bounds[i+1]) return i; return 4; }
        public static decimal Discount(int w)
        {
            int tier=Tier(w); if(tier==0) return 0;
            decimal[] low={0,0,.10m,.25m,.40m}, high={0,.10m,.25m,.40m,.60m};
            int end=tier==4?10000:Bounds[tier+1];
            return low[tier]+(high[tier]-low[tier])*(w-Bounds[tier])/(end-Bounds[tier]);
        }
        public static string Format(int w) { Tier(w); return (w/10000m).ToString("F4",CultureInfo.InvariantCulture); }
    }
    public static class SkinAllocator
    {
        public static ItemSkinState Allocate(Pool pool,RandomStream rng,int chancePercent=40, HeatEventState? heat=null, bool customerSupply=false, BalanceProfile? profile=null, string? spriteName=null)
        {
            if(chancePercent<0 || chancePercent>100) throw new ArgumentOutOfRangeException(nameof(chancePercent));
            if(rng.Below(100)>=chancePercent) return new ItemSkinState("",0,0);
            profile=profile??BalanceProfile.Default;
            // Surface-less simulations retain the original sequence. New rolls require a known host.
            var poolEntries=string.IsNullOrEmpty(spriteName) ? SkinCatalog.All : SkinCatalog.Natural;
            var skins=poolEntries.Where(s=>s.Pool==pool && (spriteName==null || StudioPortrait.IsAllowed(s.Id,spriteName))).ToArray();
            int pick=rng.Below(skins.Sum(s=>profile.SkinWeight(s)*(heat?.SupplyMultiplier(s.Id,customerSupply)??1))); var chosen=skins[0];
            foreach(var s in skins) { int weight=profile.SkinWeight(s)*(heat?.SupplyMultiplier(s.Id,customerSupply)??1); if(pick<weight) { chosen=s; break; } pick-=weight; }
            int total=0; for(int i=0;i<5;i++) total+=profile.WearWeight(i);
            int tier=0,roll=rng.Below(total);
            while(roll>=profile.WearWeight(tier)) roll-=profile.WearWeight(tier++);
            int wear=WearCalculator.Bounds[tier]+rng.Below(WearCalculator.Bounds[tier+1]-WearCalculator.Bounds[tier]);
            return new ItemSkinState(chosen.Id,wear,rng.Next());
        }
    }
    public static class SkinPriceCalculator
    {
        public static long Evaluate(long basis,ItemSkinState? state,decimal t=.7m,decimal heat=1m,BalanceProfile? profile=null)
        {
            if(basis<0 || t<0 || t>1 || heat<0) throw new ArgumentOutOfRangeException();
            var skin=state==null?null:SkinCatalog.Find(state.SkinId); if(skin==null) return basis;
            profile=profile??BalanceProfile.Default;
            try { decimal price=decimal.Round(t*basis+(1-t)*basis*profile.Multiplier(skin)*(1-profile.Discount(state!.WearUnits))*heat,0,MidpointRounding.AwayFromZero); return price>=long.MaxValue?long.MaxValue:Math.Max(basis,(long)price); }
            catch(OverflowException) { return long.MaxValue; }
        }
    }
}
