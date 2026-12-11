using System.Collections.Generic;

namespace CsSkin.Core
{
    public static class DialogueSelector
    {
        public static string? Choose(ItemSkinState? state,bool seller,HeatEventState? heat,RandomStream rng,int chance=25)
        {
            if(chance<0 || chance>100) throw new System.ArgumentOutOfRangeException(nameof(chance));
            if(state==null || SkinCatalog.Find(state.SkinId)==null) return null;
            if(rng.Below(100)>=chance) return null;
            var keys=new List<string>();
            string side=seller?"seller_":"buyer_";
            for(int i=0;i<4;i++) keys.Add("dialog_"+side+i);
            int tier=WearCalculator.Tier(state.WearUnits);
            if(tier==0) keys.Add("dialog_new");
            if(tier==4) keys.Add("dialog_scarred");
            decimal multiplier=heat?.PriceMultiplier(state)??1m;
            if(multiplier>1) keys.Add("dialog_hot");
            if(multiplier<1) keys.Add("dialog_cold");
            return keys[rng.Below(keys.Count)];
        }
    }
}
