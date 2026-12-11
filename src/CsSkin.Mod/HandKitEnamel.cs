using System;
using CsSkin.Core;

namespace CsSkin.Mod
{
    internal static partial class WorkshopVisitors
    {
        internal static int PigmentPairs(StoreClient? guest)=>guest!=null && guest==CounterGuest && guest.identifier==Artisan?Number("pigmentPairs"):0;
        internal static int EnamelWallet(StoreClient? guest)=>guest!=null && guest==CounterGuest && guest.identifier==Merchant?guest.GetBudget():0;
        internal static void DescribeEnamelBuyer(CustomUIBuilder b,StoreClient? guest,int remaining)
        {
            if(guest!=null && guest==CounterGuest && guest.identifier==Merchant)
                b.AddLabel(MarketPanel.L("enamel_buyer",guest.GetBudget(),remaining,Number("enamelMarks"),Number("enamelPaid")));
        }
        internal static bool SellPigment(StoreClient? guest,IStationCounter shop,EnamelBatch batch,ref int cash,int pairs)
        {
            if(pairs<=0 || pairs!=batch.BuySize(PigmentPairs(guest),cash) || !batch.Buy(shop,ref cash,pairs))return false;
            Set("pigmentPairs",Number("pigmentPairs")-pairs);Set("supplierCash",Number("supplierCash")+pairs*EnamelBatch.PairCost);
            return true;
        }
        internal static bool FitMeter(StoreClient? guest,IStationCounter shop,EnamelBatch batch,ref int cash)
        {
            if(guest==null || guest!=CounterGuest || guest.identifier!=Artisan || !WorkshopOrderBook.HasOwnedKit || !batch.Install(shop,ref cash))return false;
            Set("supplierCash",Number("supplierCash")+EnamelBatch.UpgradeCost);return true;
        }
        internal static bool BuyEnamel(StoreClient? guest,IStationCounter shop,EnamelBatch batch,ref int cash,int marks)
        {
            if(guest==null || !batch.Sell(shop,ref cash,marks,EnamelWallet(guest),BuyerRate))return false;
            guest.ModBudget(-batch.Gross);Set("left",guest.GetBudget());
            Set("enamelMarks",Number("enamelMarks")+marks);Set("enamelPaid",Number("enamelPaid")+batch.Gross);
            return true;
        }
    }
    internal static partial class HandKit
    {
        private static void AddEnamelButton(CustomUIBuilder b)=>b.AddButton(L("enamel_title"),()=>EnamelCard());
        private static void EnamelCard()=>EnamelCard("");
        static partial void ReadEnamelOffset(CustomUIWindow? window,ref float offset);
        static partial void RestoreEnamelOffset(CustomUIWindow window,float offset);
        private static void EnamelCard(string notice)
        {
            if(!passiveRefresh)RecoverTicket();
            if(!ArtisanOpen)
            {
                if(passiveRefresh)businessPages[25].Close();else OpenBookPage();
                return;
            }
            var batch=EnamelBatch.Read(tickets);var jar=PaintDealer.Read(tickets.Data);
            var guest=WorkshopVisitors.CounterGuest;
            int day=tickets.Day,pairs=batch.BuySize(WorkshopVisitors.PigmentPairs(guest),tickets.Cash);
            int wallet=WorkshopVisitors.EnamelWallet(guest),sale=batch.SaleSize(tickets,jar,wallet);
            int gross=sale*EnamelBatch.MarkBid,fee=EnamelBatch.Fee(gross,WorkshopVisitors.BuyerRate),basis=batch.CostShare(sale,jar.Reclaim);
            var b=BeginBusiness(25,"enamel_title",L(batch.Metered?"sheet_metered":"sheet_hand"),L("sheet_yield",batch.Yield,batch.Binder,batch.Pairs*2),ShelfJar.Sprite);
            if(notice.Length>0)b.AddLabel(L(notice));
            bool kit=WorkshopOrderBook.HasOwnedKit;
            string version=batch.Encode(),oldTin=tickets.Tin;
            tickets.Data.TryGetValue(PaintDealer.Key,out var oldJar);
            void ActionButton(string label,bool enabled,Func<bool> apply,string failure="")
            {
                b.AddButton(label,()=>{
                    tickets.Data.TryGetValue(PaintDealer.Key,out var nowJar);
                    if(businessPages[25].Builder!=b || !b.Handle.IsVisible)return;
                    if(businessPages[25].Seen!=DeskRevision()){EnamelCard();return;}
                    if(enabled && CounterFree() && day==tickets.Day && version==EnamelBatch.Read(tickets).Encode() &&
                        oldTin==tickets.Tin && oldJar==nowJar && !apply() && failure.Length>0)
                    {EnamelCard(failure);return;}
                    EnamelCard();
                });
                b.Last.SetInteractable(enabled && CounterFree());
            }
            b.AddLabel(L("enamel_stores",batch.Pairs*2,jar.Enamel?jar.Reclaim:0,PaintDealer.JarCapacity,batch.Basis,tickets.Cash))
                .AddLabel(L(batch.Metered?"enamel_meter":"enamel_basic"))
                .AddLabel(L("enamel_market",EnamelBatch.MarkBid,guest?.identifier==WorkshopVisitors.Merchant?WorkshopVisitors.BuyerRate:NetworkRate));
            if(!kit)b.AddLabel(L("enamel_missing_kit"));
            WorkshopVisitors.DescribeEnamelBuyer(b,guest,jar.Demand(day));
            b.AddLabel(guest?.identifier==WorkshopVisitors.Artisan?L("enamel_source",WorkshopVisitors.PigmentPairs(guest)*2):L("enamel_supply_hint"));
            if(guest?.identifier==WorkshopVisitors.Artisan)
            {
                if(!batch.Metered)b.AddLabel(L("enamel_screen_compare"));
                if(pairs>0)ActionButton(L("enamel_buy",pairs*2,pairs*EnamelBatch.PairCost),true,()=>
                    WorkshopVisitors.SellPigment(guest,tickets,batch,ref PlayerStore.Instance.playerCash,pairs));
                else b.AddLabel(L(WorkshopVisitors.PigmentPairs(guest)==0?"enamel_sold_out":
                    batch.Pairs>=2?"enamel_feed_full":"enamel_feed_funds"));
                if(!batch.Metered)ActionButton(L("enamel_install",EnamelBatch.UpgradeCost),kit && tickets.Cash>=EnamelBatch.UpgradeCost,()=>
                    WorkshopVisitors.FitMeter(guest,tickets,batch,ref PlayerStore.Instance.playerCash));
            }
            if(!jar.Jar)ActionButton(L("dealer_BorrowJar"),tickets.Cash>=PaintDealer.Deposit,()=>
                jar.Trade(tickets.Data,ref PlayerStore.Instance.playerCash,day,PaintTrade.BorrowJar));
            else if(jar.Reclaim==0)ActionButton(L("dealer_ReturnJar"),true,()=>
                jar.Trade(tickets.Data,ref PlayerStore.Instance.playerCash,day,PaintTrade.ReturnJar));
            else if(!jar.Enamel)b.AddLabel(L("enamel_incompatible"));
            if(batch.Runs>0)b.AddLabel(L("enamel_recipe",batch.Runs*2,batch.Binder,batch.Yield,batch.Runs*2-batch.Yield));
            bool fits=jar.Jar && (jar.Reclaim==0 || jar.Enamel) && jar.Reclaim+batch.Yield<=PaintDealer.JarCapacity;
            if(!fits && jar.Jar && (jar.Enamel || jar.Reclaim==0))b.AddLabel(L("enamel_full"));
            ActionButton(L("enamel_mix"),kit && batch.CanMix(tickets,jar,out _),()=>WorkshopOrderBook.HasOwnedKit && batch.Mix(tickets,ref PlayerStore.Instance.playerCash));
            if(jar.Enamel)
            {
                if(sale>0)
                {
                    b.AddLabel(L("enamel_bid",wallet,sale,gross,fee,gross-fee,basis,gross-fee-basis,WorkshopVisitors.BuyerRate));
                    ActionButton(L("enamel_sell",sale),(long)tickets.Cash+gross-fee<=int.MaxValue,()=>
                        WorkshopVisitors.BuyEnamel(guest,tickets,batch,ref PlayerStore.Instance.playerCash,sale));
                }
                else b.AddLabel(L("enamel_hold"));
                int pour=batch.PourSize(tickets,jar);
                ActionButton(L("enamel_pour",pour),pour>0,()=>batch.Pour(tickets));
            }
            if(batch.Sold>0)b.AddLabel(FeeLine(batch.Gross,batch.Gross,batch.InvoiceRate,batch.InvoiceCost)).AddLabel(L("enamel_receipt",batch.Sold,batch.Gross,EnamelBatch.Fee(batch.Gross,batch.InvoiceRate),batch.InvoiceCost,
                batch.Gross-EnamelBatch.Fee(batch.Gross,batch.InvoiceRate)-batch.InvoiceCost));
            if(batch.Poured>0)b.AddLabel(L("enamel_transferred",batch.Poured,batch.PourCost));
            AddShelfControls(b,guest,jar,ActionButton);
            AddMixerControls(b,guest);
            AddCaseDesk(b,batch);
            b.AddButton(L("close"),b.Handle.Close,"workshop_close").ShowBusiness(25);
            businessPages[25].Observe(EnamelCard);
        }
    }
}
