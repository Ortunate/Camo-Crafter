using System;
using System.Linq;
using CsSkin.Core;

namespace CsSkin.Mod
{
    internal static class CounterPreference
    {
        internal const string Melee="MELEE_WEAPON",Firearm="FIREARM",Tools="TOOL";
        internal static string Terms(string category,StoreClient guest)=>MarketPanel.L(category==Tools?
            "stock_tools":category==Firearm?"stock_firearms":"slip_stock_scope",guest.GetBudget());
        internal static bool Accepts(StoreClient guest,GameItem item,string category)=>
            ReferenceEquals(guest,PlayerStore.Instance.currentClientInstance?.GetClientBlueprint()) &&
            !guest.isBusinessComplete && guest.GetBudget()>0 && item!=null && !item.isDebugMenu &&
            (item.IsTag(category) || category==Tools && item.IsTag(Melee)) &&
            !item.IsTag("IMPORTANT_TAG") && !item.IsTag(GeneralHelper.DISPLAY_ONLY_TAG) &&
            !WorkshopOrderBook.ContainsBook(item) && !HandKit.CrewHeld(item) &&
            !ContrabandHelper.IsContraband(item) && !StolenHelper.IsStolenItem(item);
    }

    internal static partial class HandKit
    {
        private const string StockDay="cs_skin:slip_stock_day";
        private static StoreClient? Seated=>PlayerStore.Instance.currentClientInstance?.GetClientBlueprint();
        private static bool Here(StoreClient? guest)=>guest!=null && ReferenceEquals(guest,Seated) && WorkshopVisitors.PresentCollector(guest);
        private static WorkshopTicket? Paper()
        {
            if(tickets.Record.Length==0)return null;
            var t=WorkshopTicket.Read(tickets.Record);
            return DailyVisit.OnSlip(t.StartDay)?t:null;
        }
        internal static bool HasStockChoice=>ShowingStock;
        private static bool ShowingStock=>tickets.Data.TryGetValue(StockDay,out var date) && date==tickets.Day.ToString(System.Globalization.CultureInfo.InvariantCulture);
        private static bool CanInvite(StoreClient guest)=>!ShowingStock && ArtisanOpen && Here(guest) && WorkshopTicket.DailyAvailable(tickets) &&
            DailyVisit.CanOffer(tickets.Day,tickets.Day,WorkshopTicket.SuppliedToday(tickets).BasePay);
        internal static bool CanScheduleSuppliedReferral=>!ShowingStock && WorkshopOrderBook.HasOwnedKit &&
            CrewDesk.Booking==null && !DailyVisit.HasActiveBooking && WorkshopTicket.DailyBenchAvailable(tickets) && NetworkRate==12;
        internal static bool CanTakeSuppliedVisit(StoreClient guest)=>!DailyVisit.HasActiveBooking &&
            WorkshopOrderBook.HasOwnedKit && CanInvite(guest);

        internal static void AddSlipDialogue(StoreClient guest)
        {
            // Native dialogue choices use physical item icons; the game turns these into choice tokens.
            guest.mainDialogue.AddChoice(ItemDirectory.CreateEmptyItem("cs_skin_job_choice").SetSpriteAndShapeFromMod(ModEntry.Id,"work_order_folder"),
                L("slip_see"),L("slip_greeting"),Reply("slip_see"),()=>{
                    if(!Here(guest))return;
                    if(Paper() is WorkshopTicket old && !old.Finished){FiledSlip(old);return;}
                    if(!CanInvite(guest)){OpenFiledBook();return;}
                    var t=WorkshopTicket.SuppliedToday(tickets);
                    t.QuoteNetwork(NetworkRate);
                    OfferSlip(guest,t,true);
                },null);
            guest.mainDialogue.AddChoice(ItemDirectory.CreateEmptyItem("cs_skin_stock_choice").SetSpriteAndShape(BoxCutterTreatment.Atlas,BoxCutterTreatment.SpriteName),
                L("slip_stock"),L("slip_stock_hint"),Reply("slip_stock"),()=>StockSlip(guest),null);
        }
        private static Dialogue Reply(string key) => new Dialogue().SetText("PLAYER",L(key));

        private static CustomUIBuilder AddPaperButton(this CustomUIBuilder page,string label,Action action,string id="")
        {
            // GetWindow() hides the native paper. Keep its identity before binding the click.
            var owner=page.Handle;
            return page.AddButton(label,()=>{
                if(owner.IsAlive && owner.IsVisible)action();
            },id);
        }
        private static void OfferSlip(StoreClient guest,WorkshopTicket t,bool stripe)
        {
            var b=folder.Open("book_name",412,312);
            Header(b,L("slip_heading",guest.displayName,t.StartDay),"form_unsigned");
            b.AddLabel(L("slip_greeting"),"terms");
            bool valid=FolderImages(b,t,stripe);
            b.AddPaperButton(L(stripe?"slip_keep":"slip_full"),()=>{if(Here(guest))OfferSlip(guest,t,!stripe);},"mask");
            Amounts(b,t,stripe);
            folder.RequireVisitor(b,guest,"terms","sign","stock","mask");
            b.AddPaperButton(L("slip_sign"),()=>{
                if(!Here(guest) || t.StartDay!=tickets.Day || !CanInvite(guest) ||
                    !DailyVisit.CanOffer(t.StartDay,t.StartDay,t.QuoteGross(stripe,1)) || !t.Sign(tickets))return;
                DailyVisit.MarkSlip(stripe);
                if(tray.Handle!=null)UseCoatingTray();
                FiledSlip(t);
            },"sign");
            b.Last.SetInteractable(valid && DailyVisit.CanOffer(t.StartDay,t.StartDay,t.QuoteGross(stripe,1)));
            b.AddPaperButton(L("slip_decline"),()=>StockSlip(guest),"stock");
            b.AddPaperButton(L("form_archive_tab"),()=>Archive(0,()=>{
                if(t.StartDay==tickets.Day && CanInvite(guest))OfferSlip(guest,t,stripe);
                else ReadCurrentJob();
            }),"archive_tab");
            ShowForm(b,false);
        }

        private static void Header(CustomUIBuilder b,string heading,string status)
        {
            b.AddLabel(heading,"title").AddLabel(L(status),"stamp");
        }
        private static void Amounts(CustomUIBuilder b,WorkshopTicket t,bool stripe)
        {
            bool paid=t.Step==TicketStep.Paid;
            b.AddLabel(paid?L("form_account",t.BasePay,t.Tip,t.Fee,t.Commission(t.Clip,t.Passes)):
                L("form_quote",t.QuoteGross(stripe,1),4,t.Commission(stripe,1)),"money");
            b.AddLabel(L(paid?"form_received":"form_net",paid?t.Net:t.OperatingProfit(stripe,1)),"net");
        }
        private static bool FolderImages(CustomUIBuilder b,WorkshopTicket t,bool stripe)
        {
            b.AddLabel(L("kit_before"),"before_label").AddLabel(L(stripe?"kit_stripe":"kit_full"),"after_label");
            return Workpiece(b,t,stripe,true,folder.Pins);
        }

        private const string FiledKey="cs_skin:paid_cutter_slip:";
        private static void FileReceipt(WorkshopTicket t)
        {
            var key=FiledKey+t.StartDay.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if(t.Step==TicketStep.Paid && !tickets.Data.ContainsKey(key))tickets.Data[key]=t.Encode();
        }
        internal static void OpenFiledBook()
        {
            if(!HeatRuntime.Ready || !PlayerStore.HasInstance || !HealthData.CanRead())return;
            RecoverTicket();
            var t=Paper();
            if(t!=null && (t.Step==TicketStep.Signed || t.Step==TicketStep.Drying || t.Step==TicketStep.Paid && CrewDesk.Booking==null)){FiledSlip(t);return;}
            Archive();
        }

        private static void ReadCurrentJob()
        {
            var slip=Paper();
            if(slip!=null && (slip.Step==TicketStep.Signed || slip.Step==TicketStep.Drying || slip.Step==TicketStep.Paid))
                FiledSlip(slip);
            else if(tickets.Record.Length!=0 && !WorkshopTicket.Read(tickets.Record).Finished)OpenOtherOrders();
            else Archive();
        }
        private static CustomUIBuilder? indexPage;
        private static int indexOffset;
        private static Action? indexReturn;
        private static bool bookingChanged;
        internal static void CrewBookingChanged()=>bookingChanged=true;
        private static void RefreshCrewIndex()
        {
            if(!bookingChanged)return;
            bookingChanged=false;
            if(indexPage!=null && folder.Builder==indexPage && folder.Handle?.IsVisible==true)
                Archive(indexOffset,indexReturn,true);
        }
        private static void Archive(int offset=0,Action? returnToJob=null,bool refresh=false)
        {
            var b=folder.Open("book_name",412,312,refresh);
            indexPage=b;
            Header(b,L("slip_records"),"form_index");
            var current=Paper();
            if(current!=null)FileReceipt(current);
            var entries=new System.Collections.Generic.List<(string Label,Action? Read)>();
            var days=new System.Collections.Generic.HashSet<int>();
            if(CrewDesk.Booking is CrewOrder booking)
                entries.Add((L("crew_index",booking.Signed,booking.Due),CrewDesk.Open));
            if(tickets.Record.Length!=0)
            {
                var active=WorkshopTicket.Read(tickets.Record);
                if(!active.Finished)
                {
                    days.Add(active.StartDay);
                    returnToJob??=ReadCurrentJob;
                    if(current==null)entries.Add((L("form_open_job",active.StartDay),ReadCurrentJob));
                }
            }
            foreach(var row in tickets.Data.Where(x=>x.Key.StartsWith(FiledKey,StringComparison.Ordinal))
                .Select(x=>WorkshopTicket.Read(x.Value)).OrderByDescending(x=>x.StartDay))
            {
                days.Add(row.StartDay);
                entries.Add((L("form_archive_row",row.StartDay,row.Net),()=>FiledSlip(row,returnToJob,offset)));
            }
            foreach(var sample in WorkshopSample.Pages(tickets.SampleBook).Where(x=>!days.Contains(x.Day)).OrderByDescending(x=>x.Day))
                entries.Add((L("form_old_sample",sample.Day,WearCalculator.Format(sample.State.WearUnits)),null));
            offset=Math.Min(offset,Math.Max(0,(entries.Count-1)/3)*3);
            indexOffset=offset;indexReturn=returnToJob;
            if(entries.Count==0)b.AddLabel(L(!ArtisanOpen?"licence_gate":returnToJob!=null?"form_no_files":"slip_empty"),"terms");
            else
            {
                b.AddLabel(L("form_page",offset/3+1,(entries.Count+2)/3),"terms");
                for(int i=0;i<3 && offset+i<entries.Count;i++)
                {
                    var entry=entries[offset+i];
                    if(entry.Read==null)b.AddLabel(entry.Label,"row"+i);
                    else b.AddPaperButton(entry.Label,entry.Read,"row"+i);
                }
                if(offset>0)b.AddPaperButton(L("form_prev"),()=>Archive(offset-3,returnToJob),"prev");
                if(offset+3<entries.Count)b.AddPaperButton(L("form_next"),()=>Archive(offset+3,returnToJob),"next");
            }
            if(ArtisanOpen)b.AddPaperButton(L("form_appointments"),OpenBookPage,"appointments");
            else b.AddPaperButton(L("wilde_open"),OpenWilde,"appointments");
            if(returnToJob!=null)b.AddPaperButton(L("form_current_tab"),returnToJob,"current_tab");
            ShowForm(b,false,show:!refresh);
        }
        private static void FiledSlip(WorkshopTicket t,Action? returnToJob=null,int archiveOffset=0)
        {
            bool paid=t.Step==TicketStep.Paid;
            bool signed=t.Step==TicketStep.Signed;
            bool stripe=signed?DailyVisit.Stripe:t.Clip;
            var b=folder.Open("book_name",412,312);
            Header(b,L("slip_filed",t.StartDay),signed?"form_signed":paid?"form_paid":"form_ready");
            b.AddLabel(L(paid?"form_returned_goods":"form_property"),"terms");
            FolderImages(b,t,stripe);Amounts(b,t,stripe);
            if(!signed || WorkshopOrderBook.HasOwnedKit)
                b.AddLabel(paid?L("form_filed_note",t.CashBefore,t.PaidDayCash):L(signed?"form_signed_note":"slip_ready"),"instruction");
            if(signed)
            {
                b.AddPaperButton(L("slip_start"),UseCoatingTray,"sign");
                b.Last.SetInteractable(WorkshopOrderBook.HasOwnedKit);
                if(!WorkshopOrderBook.HasOwnedKit)b.AddLabel(L("enamel_missing_kit"),"note");
                if(t.CanReturn(tickets))b.AddPaperButton(L("form_cancel"),()=>{
                    if(tickets.Record!=t.Encode())return;
                    t.Return(tickets);
                    if(tray.Handle!=null)TrayStatus();
                    if(Here(Seated))StockSlip(Seated!);else OpenFiledBook();
                },"stock");
            }
            else if(!paid)
            {
                var customer=Seated;
                folder.RequireVisitor(b,customer,"terms","deliver");
                b.AddPaperButton(L("slip_deliver"),()=>{
                    if(!Here(customer) || tickets.Day!=t.StartDay || tickets.Record!=t.Encode())return;
                    DailyVisit.AllowHandover();t.Resume(tickets);
                    FileReceipt(t);
                    if(tray.Handle!=null)TrayStatus();
                    OpenFiledBook();
                },"deliver");
                b.Last.SetInteractable(Here(Seated) && tickets.Day==t.StartDay);
            }
            else
            {
                FileReceipt(t);
                b.AddPaperButton(L("slip_records"),()=>Archive(archiveOffset,returnToJob),"sign");
                if(returnToJob!=null)b.AddPaperButton(L("form_current_tab"),returnToJob,"current_tab");
            }
            if(!paid)b.AddPaperButton(L("form_archive_tab"),()=>Archive(0,ReadCurrentJob),"archive_tab");
            ShowForm(b,false);
        }
        internal static void UseCoatingTray()
        {
            if(tray.FocusCurrent())return;
            var t=Paper();
            if(t==null || t.Step!=TicketStep.Signed){TrayStatus();return;}
            var b=TrayPage("bench_loaded",t);
            bool stripe=DailyVisit.Stripe;
            bool valid=Workpiece(b,t,stripe,false,tray.Pins);
            var customer=Seated;
            tray.RequireVisitor(b,customer,"mask_label","apply");
            b.AddPaperButton(L("slip_apply"),()=>{
                if(!WorkshopOrderBook.HasOwnedKit || tickets.Record!=t.Encode() || !Here(customer))return;
                if(t.Start(tickets,stripe,1)){TrayStatus();OpenFiledBook();}
            },"apply");
            b.Last.SetInteractable(valid && WorkshopOrderBook.HasOwnedKit && t.HasInputs(tickets,1) &&
                DailyVisit.CanOffer(t.StartDay,t.StartDay,t.QuoteGross(stripe,1)));
            b.AddPaperButton(L("kit_cancel"),()=>{b.Handle.Close();ReadPhysicalFolder();},"cancel");
            ShowForm(b,true,true,stripe);
        }
        private static CustomUIBuilder TrayPage(string status,WorkshopTicket? t)
        {
            var b=tray.Open("licence_kit",354,282);
            trayLedger=tickets.Tin;
            trayIdleKey=null;
            b.AddLabel(L(status),"title");
            bool loaded=t?.Step==TicketStep.Signed;
            b.AddLabel(L(loaded?"bench_cup_full":"bench_cup_empty"),"cup");
            if(HandKitStock.Read(trayLedger,out var tin))b.AddLabel(L("bench_reserve",tin.Marks),"reserve");
            if(t!=null && (loaded || t.Step==TicketStep.Drying))
                b.AddLabel(L((loaded?DailyVisit.Stripe:t.Clip)?"bench_clip":"bench_no_clip"),"mask_label");
            return b;
        }
        private static void TrayStatus()
        {
            var t=Paper();
            bool ready=t?.Step==TicketStep.Drying;
            bool paid=t?.Step==TicketStep.Paid;
            var b=TrayPage(ready?"bench_coated":paid?"bench_handed":"bench_idle",t);
            if(ready)Workpiece(b,t!,t!.Clip,false,tray.Pins);
            else
            {
                trayIdleKey=paid?"bench_collected":"bench_no_piece";
                b.AddLabel(L(EmptyPaint?"note_empty":trayIdleKey),"empty_bed");
            }
            if(ready || paid)b.AddPaperButton(L(ready?"bench_handover":"bench_receipt"),OpenFiledBook,"apply");
            else b.AddPaperButton(L("workshop_title"),Open,"apply");
            if(paid && ArtisanOpen)b.AddPaperButton(L("bench_workshop"),Open,"cancel");
            else if(!ready && ArtisanOpen)b.AddPaperButton(L("enamel_title"),EnamelCard,"cancel");
            ShowForm(b,true,false,ready && t!.Clip);
        }
        internal static bool ShowingCounterStock(StoreClient guest)=>Here(guest) && ShowingStock &&
            !DailyVisit.UsingCollector && !CrewDesk.OwnsCounterWallet;
        private static void StockSlip(StoreClient guest)
        {
            if(!Here(guest) || DailyVisit.UsingCollector || CrewDesk.OwnsCounterWallet)return;
            tickets.Data[StockDay]=tickets.Day.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var b=folder.Open("slip_stock",480,335).AddLabel(CounterPreference.Terms(DailyVisit.AtAlternative(guest)?DailyVisit.Category:CounterPreference.Melee,guest),"scope");
            folder.RequireVisitor(b,guest);
            b.AddPaperButton(L("slip_trade"),b.Handle.Close,"deliver");ShowPaper(b);
        }
        internal static void ShortcutSettings()
        {
            var b=diagnostics.Open("slip_settings",420,235).AddLabel(L("slip_status",L(ArtisanOpen?"slip_licensed":"slip_unlicensed")),"version").AddLabel(WorkshopShortcut.Help(),"binding");
            b.AddPaperButton(L("close"),b.Handle.Close,WorkshopCloseButton);ShowPaper(b);
        }
    }
}
