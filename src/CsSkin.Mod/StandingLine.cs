using System;
using System.Globalization;
using System.Linq;
using CsSkin.Core;

namespace CsSkin.Mod
{
    internal static class StandingLine
    {
        internal const int Fitting=1800, BundlePrice=6, DeliveryLimit=144;
        internal static bool Installed=>TradeCase.Get("lineFitted")!=0;
        internal static int Seal=>TradeCase.Get("lineSeal");
        internal static int Grade=>TradeCase.Get("lineGrade");
        internal static int Minimum=>TradeCase.Get("lineMinimum");
        internal static int Quantity=>TradeCase.Get("lineQuantity");
        internal static int Bundles=>TradeCase.Get("lineStock");
        internal static int FeedPer(int grade)=>grade==TradeCase.Concentrate?4:1;
        internal static int BinderPer(int grade)=>grade==TradeCase.Concentrate?25:2;
        internal static int PowerPer(int grade)=>grade==TradeCase.Concentrate?11:1;
        internal static bool Eligible
        {
            get
            {
                if(!HandKit.CaseQualified || LoopMixer.Get("installed")==0 || LoopMixer.Get("reference")==0)return false;
                if(Installed || TradeCase.Get("commercialReceipt")!=0)return true;
                // The previous release retained quantity and gross, including the ordinary odd-day bid.
                var r=TradeCase.Receipt();
                return r.Length==8 && int.TryParse(r[2],out int units) && units>0 && units<=TradeCase.Capacity &&
                    int.TryParse(r[3],out int gross) && (gross==60*units || gross==62*units);
            }
        }
        // At most twelve candidates. Include already-paid feed before reserving cash for processing.
        internal static int AffordableFill(int room,int grade,int cash,int cargo)
        {
            int feed=FeedPer(grade),processing=BinderPer(grade)+PowerPer(grade),onHand=Bundles;
            for(int n=room;n>0;n--)
            {
                int missing=Math.Max(0,n*feed-onHand);
                if(missing<=cargo && n*processing+missing*BundlePrice<=cash)return n;
            }
            return 0;
        }
        internal static int OrderSize(CoatingDisplay display)
        {
            if(!Installed || Seal<=0 || Grade!=TradeCase.Concentrate || display.ConcentrateTins==0 ||
                display.Loose<=display.Attached)return 0;
            var c=TradeCase.Shelf().FirstOrDefault(l=>l.Number==Seal);
            if(c==null || (c.Tins>0 && c.Grade!=Grade))return 0;
            int ready=c.Tins;
            if(ready<Quantity && HandKit.LineShiftAvailable())
                ready+=AffordableFill(Quantity-ready,Grade,PlayerStore.Instance.playerCash,WorkshopVisitors.ExpectedLineCargo);
            return Math.Min(ready,Math.Min(Quantity,display.ConcentrateTins));
        }
        internal static int VisitChance(CoatingDisplay display)=>(display.Sign?58:46)+3*display.ConcentrateTins;
        // The route buyer brings a base purchasing allocation. The host applies endorsement once.
        internal static int PurchasingBudget(int requested)=>100+requested*(TradeCase.Price(Grade)/2+1);
        internal static void Cancel()=>TradeCase.Put("lineSeal",0);
        internal static string Terms()=>MarketPanel.L("case_line_active",Seal,MarketPanel.L(TradeCase.GradeKey(Grade)),
            Minimum,Quantity,Bundles);
    }

    internal static partial class WorkshopVisitors
    {
        internal static int ExpectedLineCargo=>CounterGuest?.identifier==Artisan?Number("lineBundles"):
            Day>=Number("next") && Number("seen",-1)!=Day?StandingLine.DeliveryLimit:0;
        internal static void BuyLineBundles(StoreClient supplier,int requested)
        {
            if(supplier!=CounterGuest || supplier.identifier!=Artisan || requested<=0)return;
            int bought=Math.Min(requested,Math.Min(Number("lineBundles"),PlayerStore.Instance.playerCash/StandingLine.BundlePrice));
            if(bought<=0)return;
            int cost=bought*StandingLine.BundlePrice;
            Set("lineBundles",Number("lineBundles")-bought);Set("supplierCash",Number("supplierCash")+cost);
            PlayerStore.Instance.playerCash-=cost;TradeCase.Put("lineStock",StandingLine.Bundles+bought);
        }
        internal static bool FitLine(StoreClient? guest)
        {
            if(guest==null || guest!=CounterGuest || guest.identifier!=Artisan || !StandingLine.Eligible ||
                StandingLine.Installed || PlayerStore.Instance.storeState!=PlayerStore.StoreState.OPEN ||
                PlayerStore.Instance.playerCash<StandingLine.Fitting)return false;
            PlayerStore.Instance.playerCash-=StandingLine.Fitting;
            Set("supplierCash",Number("supplierCash")+StandingLine.Fitting);
            TradeCase.Put("lineFitted",1);
            return true;
        }
    }

    internal static partial class HandKit
    {
        internal static bool LineShiftAvailable()=>CounterJobFree() && WorkshopOrderBook.HasOwnedKit && !WorkshopTicket.HoldsDailyBench(tickets) &&
            HandKitStock.Read(tickets.Tin,out var tin) && tin.TryReserve(tickets.Day,1,0,out _);
        private static StoreClient? lineGuest;
        private static int lineDay=-1;
        private static bool lineSupplierReady;
        internal static void CheckStandingLine()
        {
            if(!HeatRuntime.Ready || !PlayerStore.HasInstance || PlayerStore.Instance.storeState!=PlayerStore.StoreState.OPEN)
            {lineDay=-1;lineGuest=null;return;}
            var guest=PlayerStore.Instance.currentClientInstance?.GetClientBlueprint();
            int day=StoreStation.GetDayCounter();
            // The native seat can point to the supplier before OnArrival has opened their cargo.
            bool supplierReady=guest?.identifier==WorkshopVisitors.Artisan && guest==WorkshopVisitors.CounterGuest;
            if(day==lineDay && guest==lineGuest && supplierReady==lineSupplierReady)return;
            lineDay=day;lineGuest=guest;lineSupplierReady=supplierReady;ServiceLine();
        }
        private static void ServiceLine()
        {
            if(!StandingLine.Installed || StandingLine.Seal<=0 || !CaseQualified || !CounterFree() ||
                PlayerStore.Instance.storeState!=PlayerStore.StoreState.OPEN || !WorkshopOrderBook.HasOwnedKit)return;
            var c=TradeCase.Shelf().FirstOrDefault(l=>l.Number==StandingLine.Seal);
            int grade=StandingLine.Grade,quantity=StandingLine.Quantity;
            if(c==null || (grade!=TradeCase.Concentrate && grade!=TradeCase.Commercial) ||
                quantity<1 || quantity>TradeCase.Limit(grade) || (c.Tins>0 && c.Grade!=grade))return;
            int feed=StandingLine.FeedPer(grade),processing=StandingLine.BinderPer(grade)+StandingLine.PowerPer(grade);
            var guest=WorkshopVisitors.CounterGuest;
            if(guest?.identifier==WorkshopVisitors.Artisan)
            {
                // Protect the processing cost of every complete tin we can fund; buy the buffer with the rest.
                int shortfall=(3*quantity-c.Tins)*feed-StandingLine.Bundles;
                int possible=StandingLine.AffordableFill(quantity-c.Tins,grade,tickets.Cash,WorkshopVisitors.ExpectedLineCargo);
                int affordable=(tickets.Cash-processing*possible)/StandingLine.BundlePrice;
                WorkshopVisitors.BuyLineBundles(guest,Math.Min(shortfall,affordable));
            }
            int fill=Math.Min(quantity-c.Tins,Math.Min(StandingLine.Bundles/feed,tickets.Cash/processing));
            if(fill<=0 || WorkshopTicket.HoldsDailyBench(tickets) || !HandKitStock.Read(tickets.Tin,out var tin) ||
                !tin.TryReserve(tickets.Day,1,0,out var booked))return;
            c.Write(grade,c.Tins+fill,0,c.Basis+fill*(feed*StandingLine.BundlePrice+processing));
            tickets.Tin=booked;
            TradeCase.Put("lineStock",StandingLine.Bundles-fill*feed);
            PlayerStore.Instance.playerCash-=fill*processing;
        }
        private static void AddLineDesk(CustomUIBuilder b,Func<bool> live)
        {
            if(!StandingLine.Eligible){b.AddLabel(L("case_line_unlock"),"line_section");return;}
            if(!StandingLine.Installed)
            {
                var guest=WorkshopVisitors.CounterGuest;
                b.AddLabel(L("case_line_offer",StandingLine.Fitting),"line_section").AddButton(L("case_line_fit"),()=>{
                    if(live() && WorkshopVisitors.FitLine(guest))CaseDesk();
                });
                b.Last.SetInteractable(guest?.identifier==WorkshopVisitors.Artisan && tickets.Cash>=StandingLine.Fitting);
                return;
            }
            b.AddLabel(L("case_line_hint",StandingLine.Bundles),"line_section");
            b.AddButton(L("case_line_shell",TradeCase.Deposit),()=>{
                if(live() && StandingLine.Installed && TradeCase.Pack(TradeCase.Commercial,null,0,0))CaseDesk();
            });
            b.Last.SetInteractable(tickets.Cash>=TradeCase.Deposit);
            if(StandingLine.Seal>0)AddLineControls(b,live);
        }
        private static void AddLineControls(CustomUIBuilder b,Func<bool> live)
        {
            int seal=StandingLine.Seal;
            b.AddLabel(StandingLine.Terms()).AddButton(L("case_line_cancel",seal),()=>{
                if(live() && StandingLine.Seal==seal){StandingLine.Cancel();CaseDesk();}
            }).AddButton(L("case_line_retry"),()=>{
                if(live() && StandingLine.Seal==seal)
                {
                    ServiceLine();WorkshopVisitors.TryCasePickup(PlayerStore.Instance.currentClientInstance?.GetClientBlueprint());CaseDesk();
                }
            });
        }
        private static void AddLineCase(CustomUIBuilder b,TradeCase c,Func<bool> live)
        {
            if(StandingLine.Seal==c.Number){AddLineControls(b,live);return;}
            if(StandingLine.Seal>0 || c.Minimum!=0)return;
            foreach(int grade in new[]{TradeCase.Commercial,TradeCase.Concentrate})
            {
                if(c.Tins!=0 && c.Grade!=grade)continue;
                b.AddButton(L("case_line_grade",L(TradeCase.GradeKey(grade))),()=>{
                    if(live() && StandingLine.Seal==0)LineTerms(c,grade);
                },"choice_"+grade);
            }
        }
        private static string? lineFloorDraft;
        private static void LineTerms(TradeCase c,int grade)
        {
            int day=tickets.Day;
            if(!passiveRefresh)lineFloorDraft=null;
            string minimum=lineFloorDraft??TradeCase.Price(grade).ToString(CultureInfo.InvariantCulture);
            var b=BeginBusiness(31,"sheet_authority",L("case_seal",c.Number)+" · "+L(TradeCase.GradeKey(grade)),L("sheet_limit",TradeCase.Limit(grade),TradeCase.Price(grade)),TradeCase.Sprite);
            b.AddLabel(L("case_line_terms",c.Number,L(TradeCase.GradeKey(grade)),StandingLine.FeedPer(grade),
                StandingLine.BinderPer(grade),StandingLine.PowerPer(grade),TradeCase.Price(grade)));
            b.AddLabel(L("case_line_spend",3*StandingLine.BundlePrice*StandingLine.FeedPer(grade),
                StandingLine.BinderPer(grade)+StandingLine.PowerPer(grade)));
            void Edit(string value){if(businessPages[31].Builder==b)lineFloorDraft=minimum=value;}
            b.AddInput(L("case_custom_hint"),minimum,Edit,"line_floor",Edit);
            for(int i=1;i<=TradeCase.Limit(grade);i++)
            {
                int target=i;
                int gross=target*TradeCase.Price(grade);
                int cost=target*(StandingLine.BundlePrice*StandingLine.FeedPer(grade)+StandingLine.BinderPer(grade)+StandingLine.PowerPer(grade));
                if(i%2==1)b.BeginRow();
                b.BeginColumn().AddLabel(L("sheet_fill_net",gross-EnamelBatch.Fee(gross,NetworkRate)-cost));
                b.AddButton(L("case_line_authorize",target),()=>{
                    if(businessPages[31].Builder!=b || !b.Handle.IsVisible || day!=tickets.Day || !CaseQualified ||
                        !StandingLine.Installed || StandingLine.Seal!=0 ||
                        !int.TryParse(minimum,NumberStyles.None,CultureInfo.InvariantCulture,out int price) || price<=0 ||
                        !TradeCase.Shelf().Any(x=>x.Item==c.Item && x.Minimum==0 && x.Tins<=target &&
                            (x.Tins==0 || x.Grade==grade)))return;
                    TradeCase.Put("lineGrade",grade);TradeCase.Put("lineMinimum",price);
                    TradeCase.Put("lineQuantity",target);TradeCase.Put("lineSeal",c.Number);
                    b.Handle.Close();ServiceLine();CaseDesk();
                });
                b.Last.SetInteractable(StandingLine.Seal==0 && c.Minimum==0 && target>=c.Tins &&
                    (c.Tins==0 || c.Grade==grade));
                b.End();
                if(i%2==0 || i==TradeCase.Limit(grade))b.End();
            }
            b.AddButton(L("close"),b.Handle.Close,"workshop_close").ShowBusiness(31);
            businessPages[31].Observe(()=>{
                var current=TradeCase.Shelf().FirstOrDefault(box=>box.Item==c.Item);
                if(current==null)businessPages[31].Close();else LineTerms(current,grade);
            });
        }
    }
}
