using System;

namespace CsSkin.Core
{
    public sealed class PricingContext
    {
        public decimal BaseShare { get; }
        public HeatEventState? Heat { get; }
        public BalanceProfile Balance { get; }
        private readonly bool tradeBands;
        public PricingContext(decimal baseShare, HeatEventState? heat,BalanceProfile? balance=null,bool tradeBands=false)
        {
            if(baseShare<0 || baseShare>1) throw new ArgumentOutOfRangeException(nameof(baseShare));
            BaseShare=baseShare; Heat=heat; Balance=balance??BalanceProfile.Default;this.tradeBands=tradeBands;
        }
        public long Evaluate(long basis,ItemSkinState? state,bool large=false)
        {
            long alpha=SkinPriceCalculator.Evaluate(basis,state,BaseShare,Heat?.PriceMultiplier(state)??1m,Balance);
            if(!tradeBands || alpha<=basis || state==null)return alpha;
            int limit=state.SkinId=="sapphire"?56:
                state.SkinId=="rust" || state.SkinId=="mesh" || state.SkinId=="sand" || state.SkinId==BoxCutterTreatment.Finish?32:44;
            if(large)limit*=2;
            decimal premium=(decimal)alpha-basis;
            return basis+(long)decimal.Round(limit*premium/(limit+premium),0,MidpointRounding.AwayFromZero);
        }
    }
}
