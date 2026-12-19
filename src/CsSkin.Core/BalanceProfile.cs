using System;

namespace CsSkin.Core
{
    public enum Rarity { Consumer, Industrial, MilSpec, Restricted, Classified, Covert }
    public sealed class BalanceProfile
    {
        public static readonly BalanceProfile Default=new BalanceProfile(new[]{65,30,5,55,35,10,60,30,10},new[]{1.25m,1.5m,1.8m,2.4m,3.2m,4.5m},new[]{10,25,40,15,10},new[]{0m,.1m,.25m,.4m,.6m});
        private readonly int[] skinWeights,wearWeights;
        private readonly decimal[] rarityMultipliers,discounts;
        private readonly int studioWeight;
        public BalanceProfile(int[] skins,decimal[] rarities,int[] wear,decimal[] upperDiscounts,int studioWeight=1)
        {
            if(studioWeight<0 || studioWeight>1000000) throw new ArgumentOutOfRangeException(nameof(studioWeight));
            this.studioWeight=studioWeight;
            if(skins.Length!=9 || rarities.Length!=6 || wear.Length!=5 || upperDiscounts.Length!=5) throw new ArgumentException("Invalid balance table length.");
            for(int pool=0;pool<3;pool++)
            {
                int total=0;
                for(int i=pool*3;i<pool*3+3;i++) { if(skins[i]<0 || skins[i]>1000000) throw new ArgumentException("Invalid finish weight."); total+=skins[i]; }
                if(total==0) throw new ArgumentException("Every finish pool needs a positive weight.");
            }
            foreach(decimal multiplier in rarities) if(multiplier<0 || multiplier>1000) throw new ArgumentException("Invalid rarity multiplier.");
            int wearTotal=0;
            foreach(int weight in wear) { if(weight<0 || weight>1000000) throw new ArgumentException("Invalid wear weight."); wearTotal+=weight; }
            if(wearTotal==0 || upperDiscounts[0]!=0) throw new ArgumentException("Invalid wear distribution or Factory New discount.");
            decimal previous=0;
            foreach(decimal discount in upperDiscounts) { if(discount<previous || discount>1) throw new ArgumentException("Wear discounts must be monotonic within 0..1."); previous=discount; }
            skinWeights=(int[])skins.Clone(); rarityMultipliers=(decimal[])rarities.Clone(); wearWeights=(int[])wear.Clone(); discounts=(decimal[])upperDiscounts.Clone();
        }
        public int SkinWeight(Skin skin)
        {
            int index=Array.IndexOf(SkinCatalog.All,skin);
            return index >= 0 ? skinWeights[index] : Array.IndexOf(SkinCatalog.Studio,skin)>=0 ? studioWeight : 0;
        }
        public int WearWeight(int tier) => wearWeights[tier];
        public decimal Multiplier(Skin skin) => rarityMultipliers[(int)skin.Rarity]*(skin.Id=="rust"?.7m:skin.Id=="sapphire"?1.5m:1m);
        public decimal Discount(int wear)
        {
            int tier=WearCalculator.Tier(wear); if(tier==0) return 0;
            int end=tier==4?10000:WearCalculator.Bounds[tier+1];
            return discounts[tier-1]+(discounts[tier]-discounts[tier-1])*(wear-WearCalculator.Bounds[tier])/(end-WearCalculator.Bounds[tier]);
        }
    }
}
