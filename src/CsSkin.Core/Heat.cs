using System;
using System.Globalization;

namespace CsSkin.Core
{
    public sealed class HeatSelector
    {
        public string SkinId { get; }
        public Pool? Pool { get; }
        public int? MinimumWear { get; }
        public int? MaximumWear { get; }
        public int? Tier { get; }
        public HeatSelector(string skinId, Pool? pool, int? minimumWear=null, int? maximumWear=null, int? tier=null)
        {
            if(skinId!="" && SkinCatalog.Find(skinId)==null) throw new ArgumentException("Unknown finish.");
            if(pool.HasValue && !Enum.IsDefined(typeof(Pool),pool.Value)) throw new ArgumentOutOfRangeException(nameof(pool));
            if(skinId=="" && !pool.HasValue) throw new ArgumentException("A target is required.");
            if(minimumWear<0 || minimumWear>10000 || maximumWear<0 || maximumWear>10000 || minimumWear>maximumWear || tier<0 || tier>4) throw new ArgumentOutOfRangeException();
            SkinId=skinId; Pool=pool; MinimumWear=minimumWear; MaximumWear=maximumWear; Tier=tier;
        }
        public bool Matches(ItemSkinState? state)
        {
            var skin=state==null?null:SkinCatalog.Find(state.SkinId);
            if(skin==null || (SkinId!="" && skin.Id!=SkinId) || (Pool.HasValue && skin.Pool!=Pool.Value)) return false;
            int wear=state!.WearUnits;
            return (!MinimumWear.HasValue || wear>=MinimumWear.Value)
                && (!MaximumWear.HasValue || wear<MaximumWear.Value || (MaximumWear.Value==10000 && wear==10000))
                && (!Tier.HasValue || WearCalculator.Tier(wear)==Tier.Value);
        }
    }

    // Immutable snapshots can be retained by a transaction when the live event advances.
    public sealed class HeatEventState
    {
        public int AnchorDay { get; }
        public int CycleIndex { get; }
        public int CycleDays { get; }
        public uint RandomState { get; }
        public HeatSelector Selector { get; }
        public decimal Multiplier { get; }
        public bool Broad => Selector.SkinId=="";
        public int CycleStartDay { get; }
        public long NextDay => (long)CycleStartDay+CycleDays;
        internal HeatEventState(int anchor,int cycle,int days,uint random,HeatSelector selector,decimal multiplier,int? startDay=null)
        { AnchorDay=anchor; CycleIndex=cycle; CycleDays=days; RandomState=random; Selector=selector; Multiplier=multiplier; CycleStartDay=startDay??checked(anchor+cycle*days); }
        public decimal PriceMultiplier(ItemSkinState? item) => Selector.Matches(item)?Multiplier:1m;
        public int SupplyMultiplier(string skinId,bool customerSupply) => customerSupply && !Broad && Selector.SkinId==skinId?4:1;
        public string Encode() => string.Join("|","2",AnchorDay.ToString(CultureInfo.InvariantCulture),CycleIndex.ToString(CultureInfo.InvariantCulture),CycleDays.ToString(CultureInfo.InvariantCulture),RandomState.ToString(CultureInfo.InvariantCulture),Broad?"pool":"skin",Broad?((int)Selector.Pool!.Value).ToString(CultureInfo.InvariantCulture):Selector.SkinId,Multiplier.ToString(CultureInfo.InvariantCulture),CycleStartDay.ToString(CultureInfo.InvariantCulture));
        public static HeatEventState? Decode(string value)
        {
            var p=value.Split('|');
            if(!((p.Length==8 && p[0]=="1") || (p.Length==9 && p[0]=="2")) || !int.TryParse(p[1],NumberStyles.None,CultureInfo.InvariantCulture,out int anchor) || !int.TryParse(p[2],NumberStyles.None,CultureInfo.InvariantCulture,out int cycle) || !int.TryParse(p[3],NumberStyles.None,CultureInfo.InvariantCulture,out int days) || days<1 || !uint.TryParse(p[4],NumberStyles.None,CultureInfo.InvariantCulture,out uint random) || random==0 || !decimal.TryParse(p[7],NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out decimal multiplier)) return null;
            long calculated=(long)anchor+(long)cycle*days;
            int start;
            if(p[0]=="2") { if(!int.TryParse(p[8],NumberStyles.None,CultureInfo.InvariantCulture,out start) || start<anchor) return null; }
            else { if(calculated>int.MaxValue) return null; start=(int)calculated; }
            if(p[5]=="pool" && int.TryParse(p[6],out int pool) && pool>=0 && pool<=2 && (multiplier==1.5m || multiplier==.7m))
                return new HeatEventState(anchor,cycle,days,random,new HeatSelector("",(Pool)pool),multiplier,start);
            if(p[5]=="skin" && SkinCatalog.Find(p[6])!=null && (multiplier==2.5m || multiplier==.3m))
                return new HeatEventState(anchor,cycle,days,random,new HeatSelector(p[6],null),multiplier,start);
            return null;
        }
    }

    public static class HeatService
    {
        public static HeatEventState Start(int day,uint seed,int cycleDays=3,int broadChance=60,int positiveChance=50)
        {
            if(day<0 || cycleDays<1) throw new ArgumentOutOfRangeException();
            ValidateChances(broadChance,positiveChance);
            return Roll(day,0,cycleDays,new RandomStream(seed),day,broadChance,positiveChance);
        }
        public static HeatEventState Advance(HeatEventState current,int day,int? nextCycleDays=null,int broadChance=60,int positiveChance=50)
        {
            if(day<0 || nextCycleDays<1) throw new ArgumentOutOfRangeException(nameof(day));
            ValidateChances(broadChance,positiveChance);
            if(day<current.NextDay) return current;
            long pending=((long)day-current.NextDay)/(nextCycleDays??current.CycleDays)+1;
            if(pending>10000) throw new ArgumentOutOfRangeException(nameof(day),"Unreasonable heat-cycle catch-up; preserve the saved record for inspection.");
            var rng=new RandomStream(current.RandomState);
            var result=current;
            while(day>=result.NextDay)
                result=Roll(current.AnchorDay,checked(result.CycleIndex+1),nextCycleDays??current.CycleDays,rng,(int)result.NextDay,broadChance,positiveChance);
            return result;
        }
        public static HeatEventState Force(HeatEventState current,HeatSelector selector,bool positive)
        {
            if(selector.MinimumWear.HasValue || selector.MaximumWear.HasValue || selector.Tier.HasValue) throw new ArgumentException("Wear-targeted events are reserved for a later schema.");
            bool broad=selector.SkinId=="";
            return new HeatEventState(current.AnchorDay,current.CycleIndex,current.CycleDays,current.RandomState,selector,broad?(positive?1.5m:.7m):(positive?2.5m:.3m),current.CycleStartDay);
        }
        private static void ValidateChances(int broad,int positive) { if(broad<0 || broad>100 || positive<0 || positive>100) throw new ArgumentOutOfRangeException(); }
        private static HeatEventState Roll(int anchor,int cycle,int days,RandomStream rng,int startDay,int broadChance,int positiveChance)
        {
            bool broad=rng.Below(100)<broadChance;
            var selector=broad?new HeatSelector("",(Pool)rng.Below(3)):new HeatSelector(SkinCatalog.All[rng.Below(SkinCatalog.All.Length)].Id,null);
            bool positive=rng.Below(100)<positiveChance;
            return new HeatEventState(anchor,cycle,days,rng.State,selector,broad?(positive?1.5m:.7m):(positive?2.5m:.3m),startDay);
        }
    }
}
