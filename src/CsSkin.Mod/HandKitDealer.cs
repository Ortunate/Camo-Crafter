using System;
using System.Linq;
using CsSkin.Core;

namespace CsSkin.Mod
{
    internal static partial class HandKit
    {
        private static bool CounterFree()=>ArtisanOpen && tickets.Open && CounterJobFree();
        private static bool CounterJobFree()
        {
            var job=tickets.Record==""?null:WorkshopTicket.Read(tickets.Record);
            return job==null || job.Finished || job.Step==TicketStep.Signed || job.Step==TicketStep.Drying;
        }
        internal static MeshTint SupplyTint=>HandKitStock.Read(tickets.Tin,out var tin)?tin.Tint:MeshTint.Standard;
        private static void AddDealerButton(CustomUIBuilder builder)=>builder.AddButton(L("dealer_title"),OpenDealer);
        private static void OpenDealer()=>DealerCard("");
        private static void DealerCard(string notice)
        {
            if(!passiveRefresh)RecoverTicket();
            if(!ArtisanOpen){Open();return;}
            var b=BeginBusiness(23,"dealer_title",WorkshopVisitors.CounterGuest?.displayName??L("sheet_no_guest"),ShopCash(),WorkshopVisitors.RefillSprite);
            if(notice!="") b.AddLabel(notice);
            int day=tickets.Day;
            var d=PaintDealer.Read(tickets.Data);
            void Observe()=>businessPages[23].Observe(()=>DealerCard(notice),DealerRevision());
            if(!HandKitStock.Read(tickets.Tin,out var stock)){b.AddLabel(L("kit_invalid")).AddButton(L("close"),b.Handle.Close,"workshop_close").ShowBusiness(23);Observe();return;}
            var guest=WorkshopVisitors.CounterGuest;
            b.AddLabel(WorkshopVisitors.CounterTerms(guest,d,day))
                .AddLabel(L("dealer_balance",tickets.Cash,stock.Marks,stock.BlendMarks));
            if(d.Jar) b.AddLabel(L("dealer_jar",d.Reclaim,d.Reclaim==0?L("none"):
                L(d.Enamel?"enamel_name":d.Finish.StartsWith("palette_",StringComparison.Ordinal)?d.Finish:"skin_"+d.Finish),WearCalculator.Format(d.Impurity)));
            if(d.Jar && d.Reclaim>0 && d.Finish=="sapphire") b.AddLabel(L("dealer_luxury"));
            foreach(PaintTrade trade in Enum.GetValues(typeof(PaintTrade)))
            {
                var op=trade;
                if((op==PaintTrade.ReturnJar || op==PaintTrade.SellReclaim || op==PaintTrade.Refine) && !d.Jar ||
                    op==PaintTrade.BorrowJar && d.Jar || op==PaintTrade.BuyBlend && stock.Tint==MeshTint.Standard) continue;
                bool Available()=>day==tickets.Day && CounterFree() &&
                    WorkshopVisitors.CanUseCounter(guest,d,day,op,stock.Tint) &&
                    (op==PaintTrade.Buy || d.CanTrade(tickets.Data,tickets.Cash,day,op));
                b.AddButton(L("dealer_"+op),()=>{
                    if(businessPages[23].Builder!=b || !b.Handle.IsVisible || businessPages[23].Seen!=DealerRevision())return;
                    if(!Available()){DealerCard(L("dealer_unavailable"));return;}
                    if(op==PaintTrade.Buy)
                    {
                        if(WorkshopVisitors.OfferRefill(guest!))Close();
                        else DealerCard(L("dealer_unavailable"));
                        return;
                    }
                    bool done=WorkshopVisitors.TradeAtCounter(guest,d,day,op,tickets.Data,ref PlayerStore.Instance.playerCash);
                    DealerCard(L(done?"dealer_done":"dealer_unavailable"));
                });
                b.Last.SetInteractable(Available());
            }
            b.AddLabel(L("tray_title"));
            var data=tickets.Data;
            var pieces=FinishedStock().ToArray();
            var page=businessPages[23];
            foreach(var item in pieces)
            {
                b.AddButton(item.name+" #"+item.uniqueId,()=>{
                    if(page.Current(b) && ArtisanOpen && ReferenceEquals(data,tickets.Data) && day==tickets.Day)
                        TrayCard(item,false);
                });
            }
            if(pieces.Length==0) b.AddLabel(L("tray_empty"));
            b.AddButton(L("kit_title"),Open).AddButton(L("close"),b.Handle.Close,"workshop_close").ShowBusiness(23);
            Observe();
            page.CheckShelf=_=>{
                if(!ReferenceEquals(data,tickets.Data) || !ArtisanOpen){b.Handle.Close();return;}
                if(!pieces.SequenceEqual(FinishedStock()))DealerCard(notice);
            };
        }
    }
}
