using System;
using System.Collections.Generic;
using System.Linq;
using CsSkin.Core;

namespace CsSkin.Mod
{
    internal static partial class HandKit
    {
        internal static bool SeriesAccess=>ArtisanOpen && tickets.Data.ContainsKey(StationPair.BookKey);
        private const string WorkshopCloseButton = "workshop_close";
        internal static void ToggleWorkshop()
        {
            if(!HeatRuntime.Ready || CustomUIManager.Instance==null) return;
            if(window!=null && window.IsAlive && window.IsVisible && window.Get(WorkshopCloseButton)!=null) Close();
            else OpenBookPage();
        }

        internal static void OpenBookPage()
        {
            if(!HeatRuntime.Ready || !PlayerStore.HasInstance)return;
            if(ArtisanOpen && CrewDesk.AtCounter){CrewDesk.Open();return;}
            OpenOtherOrders();
        }
        internal static void OpenOtherOrders()
        {
            RecoverTicket();
            if(DepotBatch.Current(tickets.Data)?.Blocks(tickets.Day)==true)OpenDepot();
            else ShowTickets();
        }
        internal static int NetworkRate
        {
            get
            {
                if(!PlayerStore.HasInstance || !HeatRuntime.Ready)return 12;
                WorkshopRank.Import(tickets,WorkshopVisitors.LastEnamelSaleDay);
                return WorkshopRank.Rate(tickets.Data);
            }
        }
        internal static string RankProgress()
        {
            int rate=NetworkRate;
            if(rate!=12)return L("rank_master_progress",L(rate==5?"rank_master":"rank_skilled"),rate,
                WorkshopRank.Count(tickets.Data),WorkshopRank.QualityCount(tickets.Data));
            return L("rank_progress",L("rank_registered"),rate,
                Math.Min(3,WorkshopRank.Count(tickets.Data)),L(WorkshopRank.Qualified(tickets.Data)?"rank_paid":"rank_pending"));
        }
        internal static string TicketFees(WorkshopTicket ticket,bool clip,int passes)
        {
            int supplies=4*passes;
            int cost=supplies+ticket.PaintValue(passes)+ticket.Basis;
            return FeeLine(ticket.QuoteGross(clip,passes),ticket.FeeBase(clip,passes),ticket.NetworkRate,cost,ticket.Service?supplies:0);
        }
        internal static string FeeLine(int gross,int basis,int rate,int cost,int paidBefore=0)
        {
            int fee=EnamelBatch.Fee(basis,rate);
            return L("rank_fees",gross,basis,rate,fee,gross-fee-paidBefore,gross-fee-cost);
        }
        internal static void BookHeader(CustomUIBuilder builder)
        {
            builder.AddLabel(L("book_name"));
            if(ArtisanOpen)builder.AddLabel(RankProgress());
            if(LoopMixer.TrayOpen)builder.AddButton(L("mixer_tray"),()=>MixerTray());
            AddOrderDesks(builder);
            if(ArtisanOpen)builder.AddButton(L("crew_title"),()=>CrewDesk.Open());
            if(CaseQualified)builder.AddButton(L("case_title"),()=>CaseDesk());
            if(ArtisanOpen) builder.AddButton(L("visits_title"),ShowVisitorLedger);
            else LicenceNotice(builder);
        }

        private static void ShowVisitorLedger()
        {
            if(!ArtisanOpen){OpenBookPage();return;}
            var card=attendance.Open("visits_title",500,372,passiveRefresh);
            WorkshopVisitors.Describe(card);
            card.AddButton(L("jobs_title"),ShowTickets,"back");
            FinishDesk(card,"attendance");
            attendance.Observe(ShowVisitorLedger,ForecastRevision());
        }

        private static void OpenOffer(WorkshopTicket offer)
        {
            offer.QuoteNetwork(NetworkRate);
            OfferCard(offer);
        }

        private static void AddSuppliedOrder(CustomUIBuilder b)
        {
            if(!ArtisanOpen)return;
            var offer=WorkshopTicket.SuppliedToday(tickets);
            b.AddLabel(L("jobs_intro")).AddAgendaButton(L(offer.WalkInCustomer?"daily_walkin":"jobs_owner"),()=>OpenOffer(offer));
        }

        private static void AddOrderDesks(CustomUIBuilder builder)
        {
            if(!SeriesAccess) return;
            builder.BeginRow().AddButton(L("series_title"), OpenSeries);
            if(DepotAccess) builder.AddButton(L("depot_title"), OpenDepot);
            builder.End();
        }

        internal static void OpenSeries()
        {
            RecoverTicket();
            if(!SeriesAccess){Open();return;}
            var current=StationSeries.Current(tickets.Data);
            if(current!=null && current.Blocks(tickets.Day)){SeriesReceipt(current);return;}
            SeriesCard(RackPreset.Load(tickets.Data)!,false,false);
        }
        private static void SeriesCard(RackPreset preset,bool collector,bool buy,int[]? exact=null)
        {
            var order=StationSeries.Quote(tickets,preset,collector,buy,0,out string issue,exact,NetworkRate);
            var sample=StationPair.Read(preset.Sample);
            var b=BeginBusiness(32,collector?"series_collector":"series_title",L("sheet_preset",sample.Day,preset.Count),
                order==null?ShopCash():L("sheet_series",order.Advance,order.Gross-order.NetworkFee,order.Due),BoxCutterTreatment.SpriteName,sample.Left);
            int remaining=StationSeries.Remaining(tickets.Data,tickets.Day);
            b.AddLabel(L("series_capacity",remaining,StationSeries.Capacity,StationSeries.DemandDays));
            b.AddLabel(L("series_sample",sample.Day,preset.Ceiling))
                .AddLabel(L("series_sample_wear",WearCalculator.Format(StationSeries.Target(sample,BoxCutterTreatment.SpriteName,collector,tickets.Day).WearUnits),
                    WearCalculator.Format(StationSeries.Target(sample,StationPair.Mate,collector,tickets.Day).WearUnits)));
            bool visible=true;
            if(order!=null)
            {
                foreach(var p in order.Pieces)
                {
                    var state=ItemSkinState.Decode(p.After)!;
                    visible=AddSampleImage(b,p.Sprite,state,L("series_piece",p.Id,p.Estimate,
                        WearCalculator.Format(state.WearUnits),L(p.NeedsPrint?"series_print":"series_use")),2) && visible;
                    if(!p.NeedsPrint && ShopWindow.Quote(tickets,p.Id,p.Sprite,p.Estimate,NetworkRate) is ShopWindow alternative)
                        b.AddLabel(L("series_bid",p.Id,alternative.Floor));
                    if(issue!="series_stock")b.AddButton(L("series_skip",p.Id),()=>ChooseSeriesPiece(preset,collector,buy,order,p));
                }
                if(issue=="" || issue=="series_cash")
                    b.AddLabel(FeeLine(order.Gross,order.FeeBase,order.NetworkRate,order.ResourceCost)).AddLabel(L("series_terms",order.Wallet,order.Gross,order.Due,order.Prints))
                        .AddLabel(L("series_cost",order.FromFeeder,order.FromTin,order.Bought,order.ToolCost,order.Prints*4,order.Advance));
            }
            if(order!=null && order.Pieces.Any(p=>!p.NeedsPrint)) b.AddLabel(L("series_ready_fee",collector?44:24,order.Allowance));
            if(issue!="")
            {
                int missing=0;
                if(issue=="series_stock") missing=(collector?2:Math.Min(preset.Count,remaining))-order!.Pieces.Length;
                if(issue=="series_demand") missing=StationSeries.SupplyDay(tickets.Data,tickets.Day,collector?2:1);
                if(issue=="series_paint") missing=order!.Prints*4-order.FromFeeder-order.FromTin;
                if(issue=="series_cash") missing=order!.Advance-tickets.Cash;
                b.AddLabel(L(issue,missing));
            }
            if(order!=null && order.Pieces.Length>0)
                b.AddLabel(L("series_custody",string.Join(", ",order.Pieces.Select(p=>"#"+p.Id))));
            b.AddLabel(L("series_hold"));
            void rule(int count,int ceiling,FeedRule feed)=>SeriesCard(new RackPreset(preset.Sample,count,ceiling,feed),collector,buy,count==preset.Count?exact:null);
            if(!collector)b.AddButton(L("series_qty",preset.Count),()=>rule(preset.Count%3+1,preset.Ceiling,preset.Feed));
            b.AddButton(L("series_limit",preset.Ceiling),()=>rule(preset.Count,preset.Ceiling==60?120:preset.Ceiling==120?224:60,preset.Feed))
                .AddButton(L("series_feed",L("series_feed_"+(int)preset.Feed)),()=>rule(preset.Count,preset.Ceiling,(FeedRule)(((int)preset.Feed+1)%3)));
            var pages=tickets.Data[StationPair.BookKey].Split(';');
            if(pages.Length>1)b.AddButton(L("series_card"),()=>SeriesCard(new RackPreset(pages[(Array.IndexOf(pages,preset.Sample)+1)%pages.Length],
                preset.Count,preset.Ceiling,preset.Feed),collector,buy));
            if(!StationSeries.HasRack(tickets.Data))
                b.AddButton(L(buy?"series_lease":"series_buy"),()=>SeriesCard(preset,collector,!buy,exact));
            if(StationSeries.CollectorVisit(tickets)) b.AddButton(L(collector?"series_title":"series_collector"),()=>SeriesCard(preset,!collector,buy));
            if(exact!=null)b.AddButton(L("series_reset"),()=>SeriesCard(preset,collector,buy));
            b.AddButton(L("series_confirm"),()=>{
                if(!visible || !SeriesAccess || order==null || !order.Confirm(tickets,preset,0,ref PlayerStore.Instance.playerCash,exact))
                {OpenSeries();return;}
                b.Handle.Close();RecoverTicket();
            },"sign").AddButton(L("kit_cancel"),b.Handle.Close,"back").ShowBusiness(32);
            b.Handle.Get("sign")?.SetInteractable(visible && issue=="" && order!=null);
        }
        private static void ChooseSeriesPiece(RackPreset preset,bool collector,bool buy,StationSeries order,RackPiece old)
        {
            var b=BeginBusiness(33,"sheet_replace",L("series_skip",old.Id),L("sheet_bid",old.Estimate),old.Sprite,ItemSkinState.Decode(old.After));
            var ids=order.Pieces.Select(p=>p.Id).ToArray();
            int slot=Array.IndexOf(ids,old.Id);
            bool hasReplacement=false;
            foreach(var p in StationSeries.Candidates(tickets,preset,collector))
            {
                if(ids.Contains(p.Id) || collector && p.Sprite!=old.Sprite)continue;
                hasReplacement=true;
                var state=ItemSkinState.Decode(p.After)!;
                b.AddButton(L("series_candidate",L(p.Sprite==StationPair.Mate?"series_knife":"series_cutter"),
                    p.Id,p.Estimate,WearCalculator.Format(state.WearUnits),L(p.NeedsPrint?"series_print":"series_use")),()=>{
                    var selected=(int[])ids.Clone();
                    selected[slot]=p.Id;
                    b.Handle.Close();SeriesCard(preset,collector,buy,selected);
                },"choice_"+p.Id);
            }
            if(!hasReplacement)b.AddLabel(L("series_no_replacement"));
            b.AddButton(L("kit_cancel"),()=>{b.Handle.Close();SeriesCard(preset,collector,buy,ids);},"back").ShowBusiness(33);
        }
        private static void SeriesReceipt(StationSeries o)
        {
            var b=BeginBusiness(34,"sheet_series_record",L(o.Collector?"series_collector":"series_title"),L(o.Step==SeriesStep.Paid?"sheet_shop_received":o.Step==SeriesStep.Booked?"sheet_due":"sheet_zero",o.Step==SeriesStep.Paid?o.Gross-o.NetworkFee:o.Step==SeriesStep.Booked?o.Gross:0,o.Due),"work_order_folder");
            b.AddLabel(L("series_summary",string.Join(", ",o.Pieces.Select(p=>"#"+p.Id)),o.Done,o.Prints,o.Due));
            if(o.Step==SeriesStep.Returned)b.AddLabel(L("sheet_unpaid"));
            else
            {
                string fees=FeeLine(o.Gross,o.FeeBase,o.NetworkRate,o.ResourceCost);
                b.AddLabel(o.Step==SeriesStep.Paid?fees:L("sheet_estimate",fees));
            }
            b.AddLabel(L("series_state_"+(int)o.Step,o.Gross,o.Step==SeriesStep.Paid?o.Wallet-o.Gross:o.Wallet));
            if(o.Step==SeriesStep.Booked)b.AddButton(L("jobs_withdraw"),()=>{o.Withdraw(tickets,ref PlayerStore.Instance.playerCash);OpenSeries();});
            b.AddButton(L("close"),b.Handle.Close,"workshop_close").ShowBusiness(34);
        }
    }
}
