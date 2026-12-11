using System.Collections.Generic;
using System.Linq;
using System;
using CsSkin.Core;

namespace CsSkin.Mod
{
    internal static partial class HandKit
    {
        static partial void RegisterTicketDrop(CustomUIBuilder builder,WorkshopTicket t);
        static partial void RegisterTicketDrag(CustomUIBuilder builder);
        private static string TicketName(WorkshopTicket t) => L(t.WalkInCustomer ? "daily_walkin" : t.PaletteOrder ? "palette_owner" : t.Restoration ? "restore_owner" : t.Reference!=null ? "return_worker" : t.Service ? "jobs_owner" : "jobs_buyer");
        private static void RenderAgendaOffer(WorkshopTicket t)
        {
            var b=BeginBusiness(10,"sheet_offer",TicketName(t),L("sheet_range",t.BasePay,t.BasePay+t.TipLimit,t.Wallet),t.Sprite,t.Result(t.Reference?.State.KeepStripe??true,1));
            string detail=L(t.PaletteOrder ? "palette_dark" : t.Restoration ? "restore_patch" :
                t.Reference==null ? "kit_stripe" : t.Reference.State.KeepStripe ? "return_band" : "return_full");
            b.AddLabel(L(t.PaletteOrder ? "daily_palette_owner" : t.Service ? "daily_supplied_owner" : "daily_shop_owner"))
                .AddLabel(L("daily_offer", detail,t.BasePay,t.BasePay+t.TipLimit,t.Wallet));
            b.AddLabel(TicketFees(t,t.Reference?.State.KeepStripe??true,1));
            DailyVisit.Describe(b,t.StartDay,t.StartDay,t.BasePay);
            if(t.Reference!=null) b.AddLabel(L("sample_reference",t.Reference.Day));
            if(t.AllowsSecond) b.AddLabel(L("daily_extended",t.StartDay+1,t.Wallet));
            else b.AddLabel(L("daily_today",t.StartDay));
            bool needsCash = !t.Service && tickets.Cash < 4;
            if (needsCash) b.AddLabel(L("jobs_need_advance"));
            bool busy=!needsCash && !t.HasInputs(tickets,1);
            if (busy) b.AddLabel(L("jobs_unavailable"));
            var quotedBuyer=PlayerStore.Instance.currentClientInstance?.GetClientBlueprint();
            b.AddButton(L("jobs_accept"), () => {
                if(!b.Handle.IsAlive || !b.Handle.IsVisible || !ReferenceEquals(quotedBuyer,PlayerStore.Instance.currentClientInstance?.GetClientBlueprint()) ||
                    !ArtisanOpen || !tickets.Open || !DailyVisit.CanOffer(t.StartDay,t.StartDay,t.BasePay) || !t.Sign(tickets))return;
                b.Handle.Close();
                RecoverTicket();
                if(appointments.Handle?.IsVisible==true)RefreshBusinessDesks();
                else TicketAction(null);
            }, "accept")
                .AddButton(L("kit_cancel"),()=>{b.Handle.Close();ShowTickets();},"back").ShowBusiness(10);
            if (needsCash || busy || !DailyVisit.CanOffer(t.StartDay,t.StartDay,t.BasePay)) b.Handle.Get("accept")?.SetInteractable(false);
        }
        private static void AppointmentTab(int tab)=>TicketAction(null,tab);
        private static void TicketAction(Action? action,int tab=-1)
        {
            try
            {
                if (!HeatRuntime.Ready || !PlayerStore.HasInstance) { Close(); return; }
                if(action!=null){action();RecoverTicket();}
                var series=StationSeries.Current(tickets.Data);
                if(tab<0 && series?.Step==SeriesStep.Booked) { SeriesReceipt(series); return; }
                var pair=StationPair.Current(tickets.Data);
                if(tab<0 && pair?.Step==PairStep.Booked) { PairStatus(pair); return; }
                var currentSlip=Paper();
                if(tab<0 && currentSlip!=null && (currentSlip.Step==TicketStep.Signed || currentSlip.Step==TicketStep.Drying)){FiledSlip(currentSlip);return;}
                var t=tickets.Record==""?null:WorkshopTicket.Read(tickets.Record);
                if(tab<0)tab=t?.Finished==true?2:0;
                var builder=appointments.Open("jobs_title",506,400,passiveRefresh);
                builder.AddLabel(L("desk_date",tickets.Day),"day").AddLabel(L("agenda_"+tab),"heading");
                for(int n=0;n<3;n++){int go=n;builder.AddAgendaButton(L("agenda_"+n),()=>AppointmentTab(go),"tab"+n);builder.Last.SetInteractable(n!=tab);}
                builder.BeginScroll(238);
                if(tab==1)
                {
                    int count=0;
                    void due(int date,string title,Action read)
                    {if(date>tickets.Day){builder.AddAgendaButton(L("agenda_due",date,title),read);count++;}}
                    if(t!=null && !t.Finished)due(t.Due,TicketName(t),()=>AppointmentTab(0));
                    if(pair?.Step==PairStep.Booked)due(pair.Due,L("pair_title"),()=>PairStatus(pair));
                    if(series?.Step==SeriesStep.Booked)due(series.Due,L("series_title"),()=>SeriesReceipt(series));
                    var depot=DepotBatch.Current(tickets.Data);
                    if(depot!=null && !depot.Paid)due(depot.Due,L("depot_title"),OpenDepot);
                    if(tickets.Data.TryGetValue(CrewOrder.Key,out var raw)){
                        var crew=CrewOrder.Read(raw);if(!crew.Closed)due(crew.Due,L("crew_title"),CrewDesk.Open);}
                    if(count==0)builder.AddLabel(L("agenda_no_future"));
                    EndAgenda(builder,tab);return;
                }
                if(tab==2)
                {
                    foreach(var entry in tickets.Data.Where(kv=>kv.Key.StartsWith(FiledKey,StringComparison.Ordinal)).Select(kv=>WorkshopTicket.Read(kv.Value)).OrderByDescending(x=>x.StartDay))
                        builder.AddAgendaButton(L("form_archive_row",entry.StartDay,entry.Net),()=>FiledSlip(entry));
                    if(pair!=null && pair.Step!=PairStep.Booked)builder.AddAgendaButton(L("agenda_due",pair.Day,L("pair_title")),()=>PairStatus(pair));
                    if(series!=null && series.Step!=SeriesStep.Booked)builder.AddAgendaButton(L("agenda_due",series.Day,L("series_title")),()=>SeriesReceipt(series));
                    if(t==null || !t.Finished){
                        if(!tickets.Data.Keys.Any(k=>k.StartsWith(FiledKey,StringComparison.Ordinal)) && pair==null && series==null)
                            builder.AddLabel(L("agenda_no_settled"));
                        EndAgenda(builder,tab);return;
                    }
                }
                if(tab==0 && tickets.Data.TryGetValue(CrewOrder.Key,out var crewRecord)){
                    var crew=CrewOrder.Read(crewRecord);
                    if(!crew.Closed && crew.Due<=tickets.Day)builder.AddAgendaButton(L("agenda_due",crew.Due,L("crew_title")),CrewDesk.Open);
                }
                if(tab==0 && currentSlip!=null && !currentSlip.Finished)
                    builder.AddAgendaButton(L("form_open_job",currentSlip.StartDay),()=>FiledSlip(currentSlip));
                if(!ArtisanOpen)
                {
                    if(tickets.SampleBook.Length!=0 || tickets.Data.ContainsKey(StationPair.BookKey))
                        builder.AddAgendaButton(L("sample_book"),()=>OpenSampleBook());
                    if(tickets.Data.ContainsKey(ShopWindow.StockKey)) builder.AddAgendaButton(L("window_title"),DisplayCard);
                    if(tickets.Data.ContainsKey(DepotBatch.Key)) builder.AddAgendaButton(L("depot_title"),OpenDepot);
                }
                if(tab==0 && series!=null && (!ArtisanOpen || series.Blocks(tickets.Day))) builder.AddAgendaButton(L("agenda_due",series.Due,L("series_title")),()=>SeriesReceipt(series));
                if(tab==0 && pair!=null && (!ArtisanOpen || pair.Blocks(tickets.Day))) builder.AddAgendaButton(L("agenda_due",pair.Due,L("pair_title")),()=>PairStatus(pair));

                if (t != null && t.Step == TicketStep.Signed)
                {
                    builder.AddLabel(TicketName(t))
                        .AddLabel(L(t.PaletteOrder ? "palette_signed" : t.Sprite=="crowbar" ? "return_signed" : "jobs_signed", t.StartDay))
                        .AddAgendaButton(t.PaletteOrder ? TintLabel(t.Tint) : L("jobs_swatch"), () => JobPreview(t, t.Restoration, 1), "ticket")
                        .AddAgendaButton(L(t.PaletteOrder ? "palette_piece" : t.Restoration ? "restore_piece" : t.Reference==null ? "jobs_cutter" : "return_crowbar"), () => JobPreview(t, t.Restoration, 1), "cutter");
                    RegisterTicketDrop(builder,t);
                    builder.AddAgendaButton(L("jobs_withdraw"), () => TicketAction(() => t.Return(tickets)));
                    EndAgenda(builder,tab);
                    RegisterTicketDrag(builder);
                    return;
                }
                if (t != null && (tab==2 || !t.Finished))
                {

                    builder.AddLabel(TicketName(t));
                    DailyVisit.ShowReceipt(builder,"daily",t.StartDay);
                    if (t.Step == TicketStep.Paid)
                    {
                        builder.AddLabel(TicketFees(t,t.Clip,t.Passes));
                        builder.AddLabel(L("jobs_paid", t.BasePay, t.Tip, t.Fee, t.Commission(t.Clip,t.Passes), t.Net))
                            .AddLabel(L("jobs_balances", t.CashBefore, t.PaidDayCash))
                            .AddLabel(L(t.PaletteOrder ? "palette_collected" : t.Restoration ? "restore_collected" : t.Reference!=null ? "return_collected" : t.Service ? "jobs_service_return" : "jobs_stock_sold", t.Marks, t.Passes, t.Due));
                        if(t.Daily) builder.AddLabel(L("daily_margin",t.Basis,t.PaintValue(t.Passes),t.Fee,t.OperatingProfit(t.Clip,t.Passes)));
                        JobImages(builder,t,t.Clip,t.Passes,appointments.Pins);
                    }
                    else if (t.LegacyUnverified)
                        builder.AddLabel(L("jobs_legacy_unverified"))
                            .AddAgendaButton(L("jobs_archive"), () => TicketAction(() => t.ArchiveLegacy(tickets)));
                    else if (t.Step == TicketStep.Archived) builder.AddLabel(L("jobs_archived"));
                    else if (t.Step == TicketStep.Returned) builder.AddLabel(L(t.PaletteOrder ? "palette_withdrawn" : t.Restoration ? "restore_withdrawn" : t.Reference==null ? "jobs_returned" : "return_withdrawn"));
                    else if (!t.Service && (t.Step == TicketStep.Drying || t.Step == TicketStep.Collecting) &&
                        tickets.Day == t.Due && (!tickets.InventoryReady || tickets.Item(t.ItemId) == null))
                    {
                        builder.AddLabel(L(tickets.InventoryReady ? "jobs_pickup_missing" : "jobs_pickup_loading"))
                            .AddAgendaButton(L("jobs_retry"), () => {RecoverTicket();ShowTickets();});
                        if(tickets.InventoryReady && t.CanReturn(tickets))
                            builder.AddAgendaButton(L("jobs_withdraw"),()=>TicketAction(()=>t.Return(tickets)));
                    }
                    else if (t.Step == TicketStep.Drying)
                        builder.AddLabel(L("jobs_wait", t.Due, t.Marks, t.Fee))
                            .AddAgendaButton(L("jobs_abandon"), () => TicketAction(() => t.Return(tickets)));
                    else builder.AddLabel(L("jobs_recover"));

                }
                if(tab==2){EndAgenda(builder,tab);return;}
                bool daily=ArtisanOpen && WorkshopTicket.DailyAvailable(tickets);
                if(daily && tickets.SampleBook.Length!=0)
                {
                    int pay=WorkshopTicket.SuppliedToday(tickets).BasePay;
                    if(DailyVisit.CanOffer(tickets.Day,tickets.Day,pay))AddSuppliedOrder(builder);
                    else DailyVisit.Describe(builder,tickets.Day,tickets.Day,pay);
                }
                if (ArtisanOpen && WorkshopTicket.StoryAvailable(tickets))
                {
                    WorkshopSample? reference=null;
                    var lead=WorkshopEnquiry.Select(tickets,out reference);
                    if(ShopWindow.Referral(tickets.Data,tickets.Day)!=null) builder.AddLabel(L("window_referral"));
                    if(lead==Enquiry.Pair)
                        builder.AddAgendaButton(L("pair_title"),()=>ChoosePair(null));
                    else if (lead==Enquiry.Palette && HandKitStock.Read(tickets.Tin,out var stock))
                    {
                        if (stock.Tint==MeshTint.Standard)
                            builder.AddAgendaButton(L("palette_title"),()=>OpenPalette(MeshTint.Dark));
                        else if (stock.BlendMarks>=4)
                        {
                            var trial=WorkshopTicket.PaletteTrial(tickets.Day,stock.Tint).AtDailyRates();
                            builder.AddAgendaButton(TicketName(trial),()=>OpenOffer(trial));
                        }
                        else AddDealerButton(builder);
                    }
                    else if (lead==Enquiry.Restoration)
                        builder.AddAgendaButton(L("restore_owner"), OpenRestorationOffer);
                    else if (lead==Enquiry.Return && reference!=null)
                    {
                        var offer=WorkshopTicket.ReturnVisit(tickets.Day,reference).AtDailyRates();
                        builder.AddAgendaButton(TicketName(offer),()=>OpenOffer(offer));
                    }
                    else
                    {
                        var grid = WorkshopInventory.Main;
                        bool found = false;

                        if (grid != null) foreach (var item in grid.childItems)
                        {
                            if (!Eligible(item)) continue;
                            int id = item.GetUniqueID(), bid = tickets.BareBid(id);
                            if (bid == 0 || bid + Math.Min(8, bid / 2) > 140) continue;
                            found = true;
                            var offer = WorkshopTicket.Offer(tickets.Day, id, bid).AtDailyRates();
                            builder.AddAgendaButton(L("jobs_buyer") + " · " + item.name + " #" + id, () => OpenOffer(offer));
                        }
                        if (!found) builder.AddLabel(L("jobs_no_stock"));
                    }
                }
                else if (ArtisanOpen && !daily && (t == null || t.Finished)) builder.AddLabel(L(tickets.Open ? "jobs_next" : "jobs_closed"));
                BookHeader(builder);EndAgenda(builder,tab);
            }
            catch (Exception ex)
            {
                ModEntry.Warning("Workshop counter: " + ex.Message);
                if(passiveRefresh)return;
                Card().AddLabel(L("jobs_recover")).AddButton(L("close"), Close).Show();
            }
        }
        private static CustomUIBuilder AddAgendaButton(this CustomUIBuilder b,string label,Action action,string id="")
        {
            return b.AddButton(label,()=>{
                if(appointments.Builder==b && b.Handle.IsAlive && b.Handle.IsVisible && appointments.Seen==AgendaRevision())action();
            },id);
        }

        private static void EndAgenda(CustomUIBuilder builder,int tab)
        {
            builder.End().AddAgendaButton(L("slip_records"),()=>Archive(),"back");
            FinishDesk(builder,"agenda");
            appointments.Observe(()=>AppointmentTab(tab),AgendaRevision());
        }
    }
}
