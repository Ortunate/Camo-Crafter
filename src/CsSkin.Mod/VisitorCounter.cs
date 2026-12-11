using System;
using System.Collections.Generic;
using CsSkin.Core;

namespace CsSkin.Mod
{
    internal static partial class WorkshopVisitors
    {
        private static StoreClient? departedArtisan;
        // A queue entry or a reconstructed factory object cannot transact through the hand kit.
        internal static StoreClient? CounterGuest
        {
            get
            {
                if(!HandKit.ArtisanOpen)return null;
                var guest=PlayerStore.Instance.currentClientInstance?.GetClientBlueprint();
                if(guest==null || guest.isBusinessComplete)return null;
                if(guest.identifier==Artisan && guest!=departedArtisan && Number("seen",-1)==Day)return guest;
                if(guest.identifier==Merchant && Current(Merchant) && Number("arrived",-1)==Day)return guest;
                return null;
            }
        }
        internal static (int,int,int,string) CounterStock=>(Number("offered",-1),Number("soldRefill",-1),Number("supplierCash"),Get("blendCargo"));
        internal static bool OfferRefill(StoreClient guest)
        {
            if(guest!=CounterGuest || guest.identifier!=Artisan || Number("soldRefill",-1)==Day)return false;
            if(Number("offered",-1)==Day)return true;
            if(!PlayerStore.Instance.TryAddDirectSellingItemToTable(Paint,false,false,false,0))return false;
            Set("offered",Day);
            return true;
        }

        internal static string CounterTerms(StoreClient? guest,PaintDealer dealer,int day)
        {
            if(guest==null)return MarketPanel.L("dealer_absent");
            if(guest.identifier==Artisan)return MarketPanel.L("dealer_supplier",
                Number("soldRefill",-1)==day?0:Marks,day>dealer.BoughtThrough && AvailableBlend(HandKit.SupplyTint)?Marks:0,Number("supplierCash"));
            return MarketPanel.L("dealer_customer",guest.GetBudget(),dealer.Demand(day),
                Number("sealedMarks")+Number("tealMarks")+Number("reclaimMarks")+Number("enamelMarks"));
        }

        private static bool AvailableBlend(MeshTint tint)=>tint!=MeshTint.Standard && Get("blendCargo")==tint.ToString();
        internal static bool CanUseCounter(StoreClient? expected,PaintDealer dealer,int day,PaintTrade operation,MeshTint tint)
        {
            if(operation==PaintTrade.BorrowJar || operation==PaintTrade.ReturnJar || operation==PaintTrade.Refine)return true;
            if(expected==null || day!=Day || expected!=CounterGuest)return false;
            switch(operation)
            {
                case PaintTrade.Buy: return expected.identifier==Artisan && Number("soldRefill",-1)!=day;
                case PaintTrade.BuyBlend: return expected.identifier==Artisan && AvailableBlend(tint) && tint==HandKit.SupplyTint;
                case PaintTrade.Sell: return expected.identifier==Merchant && expected.GetBudget()>=PaintDealer.Bid;
                case PaintTrade.SellReclaim:
                    int marks=Math.Min(dealer.Reclaim,dealer.Demand(day));
                    return expected.identifier==Merchant && marks>0 && expected.GetBudget()>=2*marks;
                default: return false;
            }
        }

        // The store journal and the guest share the same synchronous button transaction.
        // Native counter sales invoke onItemBought instead. They spend this very same wallet.
        internal static bool TradeAtCounter(StoreClient? guest,PaintDealer dealer,int day,PaintTrade op,
            Dictionary<string,string> data,ref int cash)
        {
            if(op==PaintTrade.Buy || day!=Day || !CanUseCounter(guest,dealer,day,op,HandKit.SupplyTint))return false;
            int before=cash;
            int priorMarks=dealer.Reclaim;
            string finish=dealer.Finish;
            int impurity=dealer.Impurity;
            if(!dealer.Trade(data,ref cash,day,op))return false;
            int shopDelta=cash-before;
            if(op==PaintTrade.BuyBlend)
            {
                Set("blendCargo","");Set("supplierCash",Number("supplierCash")-shopDelta);
            }
            else if(op==PaintTrade.Sell || op==PaintTrade.SellReclaim)
            {
                guest!.ModBudget(-shopDelta);
                Set("left",guest.GetBudget());
                if(op==PaintTrade.Sell)Set("tealMarks",Number("tealMarks")+Marks);
                else
                {
                    int reclaim=priorMarks-dealer.Reclaim;
                    Set("reclaimMarks",Number("reclaimMarks")+reclaim);
                    var lot=finish+"|"+impurity+"|"+reclaim;
                    var prior=Get("reclaimLots");
                    Set("reclaimLots",prior.Length==0?lot:prior+";"+lot);
                }
            }
            return true;
        }
    }
}
