using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using CsSkin.Core;
using HarmonyLib;

namespace CsSkin.Mod
{
    internal sealed class CoatingDisplay
    {
        internal decimal Attached;
        internal long Loose;
        internal int GradedMarks;
        internal int CaseGrades;
        internal int ConcentrateTins;
        internal bool Sign;
        internal decimal Interest=>Attached+Loose;
        internal int Chance=>(Sign?32:8)+(int)Math.Min(42,decimal.Floor(Interest/4));
        internal int BaseWallet=>80+(int)Math.Min(920,decimal.Floor(Interest*2));

        internal static CoatingDisplay Read()
        {
            var display=new CoatingDisplay();
            var grid=EmporiumEntry.Instance?.showcaseElement;
            if(grid==null)return display;
            var neutral=new PricingContext(Settings.BaseShare,null,Settings.Balance,true);
            var seen=new HashSet<GameItem>();
            var seals=new HashSet<int>();
            var cases=new HashSet<int>();
            foreach(var item in grid.childItems)
            {
                if(item==null || !seen.Add(item))continue;
                if(item.identifier==WorkshopOrderBook.Sign){display.Sign=true;continue;}
                if(item.identifier==TradeCase.Id)
                {
                    if(TradeCase.Read(item) is TradeCase stock && stock.Tins>0 && cases.Add(stock.Number) && GeneralHelper.IsItemOwned(item))
                    {
                        display.Loose+=stock.Bid*stock.Tins;
                        display.CaseGrades|=stock.Grade;
                        if(stock.Grade==TradeCase.Concentrate)display.ConcentrateTins=Math.Max(display.ConcentrateTins,stock.Tins);
                    }
                    continue;
                }
                if(item.identifier==ShelfJar.Id)
                {
                    if(ShelfJar.Read(item) is ShelfJar lot && seals.Add(lot.Serial) && GeneralHelper.IsItemOwned(item))
                    {
                        display.Loose+=lot.Marks*EnamelBatch.MarkBid;
                        display.GradedMarks=Math.Min(PaintDealer.JarCapacity,display.GradedMarks+lot.Marks);
                    }
                    continue;
                }
                if(item.identifier==WorkshopVisitors.Paint)
                {
                    display.Loose+=(long)Math.Max(0,item.unitCount)*WorkshopVisitors.PaintValue;
                    continue;
                }
                var state=ModEntry.State(item);
                if(SkinCatalog.Find(state?.SkinId??"")==null)continue;
                bool bypass=Pricing.Bypass;
                Pricing.Bypass=true;
                try
                {
                    long bare=item.GetCurrentValue(false,false,false,false,0);
                    if(bare<=0 || bare>=int.MaxValue)continue;
                    long quote=Pricing.Cap(neutral.Evaluate(bare,state,Pricing.Large(item)));
                    display.Attached+=0.85m*Math.Max(0,quote-bare);
                }
                finally{Pricing.Bypass=bypass;}
            }
            return display;
        }
    }

    // Preserve the host's event and attachment calculations in both native display valuations.
    [HarmonyPatch]
    internal static class NativeDisplayValue
    {
        static IEnumerable<MethodBase> TargetMethods()=>new[]{AccessTools.Method(typeof(ShowcaseHelper),"GetTypeTotalValue"),
            AccessTools.Method(typeof(ShowcaseHelper),"GetDisplayCaseType")};
        internal static void Prefix(out bool __state){__state=Pricing.Bypass;Pricing.Bypass=true;}
        internal static void Finalizer(bool __state)=>Pricing.Bypass=__state;
    }

    [HarmonyPatch]
    internal static class LoadedShowcaseCredential
    {
        static IEnumerable<MethodBase> TargetMethods()=>new[]{AccessTools.Method(typeof(ShowcaseHelper),"HasShowcaseSpecialItem"),
            AccessTools.Method(typeof(ShowcaseHelper),"HasMerchandise")};
        static void Prefix()
        {
            var items=EmporiumEntry.Instance?.showcaseElement?.childItems;
            if(items==null)return;
            foreach(var item in items)
                if(item.identifier==WorkshopOrderBook.Sign && !item.IsTag("SHOWCASE_SPECIAL_ITEM_TAG"))
                    ShowcaseHelper.InitShowcaseSpecialItem(item,HandKit.ArtisanId);
        }
    }

    internal static partial class WorkshopVisitors
    {
        internal const string Paint="cs_skin_harbor_teal_refill";
        internal const string RefillSprite="harbor_teal_refill";
        internal const int Marks=4, PaintValue=PaintDealer.Bid;
        internal const string Collector="cs_skin_coated_buyer",Merchant="cs_skin_paint_buyer",Artisan="cs_skin_retired_artisan";
        private static StoreClient? departedCollector;
        private static int Day=>StoreStation.GetDayCounter();
        private static string Get(string key)=>ModHelper.GetModData(ModEntry.Id,"visitor_v1_"+key,"");
        private static int Number(string key,int fallback=0)=>int.TryParse(Get(key),out var value)?value:fallback;
        private static void Set(string key,string value)=>ModHelper.SetModData(ModEntry.Id,"visitor_v1_"+key,value);
        private static void Set(string key,long value)=>Set(key,value.ToString(System.Globalization.CultureInfo.InvariantCulture));

        internal static void Enable()
        {
            PaintPhone.Enable();
            foreach(string id in new[]{Collector,Merchant,Artisan,WholesaleBuyer})
                StoreClientListDict.storeClientDict[id]=()=>Create(id);
            StoreClientListDict.storeClientDict[CrewDesk.Pickup]=CrewDesk.CreatePickup;
            StoreClientListDict.storeClientDict[DailyVisit.Pickup]=DailyVisit.CreatePickup;
            ModHook.OnGenerateCustomerLate+=CrewDesk.Queue;
            ModHook.OnGenerateCustomerLate+=ScheduleArtisan;
        }
        internal static void Disable()
        {
            PaintPhone.Disable();
            departedArtisan=null;departedCollector=null;
            StoreClientListDict.storeClientDict.Remove(CrewDesk.Pickup);
            StoreClientListDict.storeClientDict.Remove(DailyVisit.Pickup);
            ModHook.OnGenerateCustomerLate-=CrewDesk.Queue;
            ModHook.OnGenerateCustomerLate-=ScheduleArtisan;
            foreach(string id in new[]{Collector,Merchant,Artisan,WholesaleBuyer})StoreClientListDict.storeClientDict.Remove(id);
        }
        internal static GameItem CreatePaint()
        {
            var item=ItemDirectory.CreateEmptyItem(Paint).SetSpriteAndShapeFromMod(ModEntry.Id,RefillSprite);
            item.name=MarketPanel.L("visits_refill");
            item.shortDescription=MarketPanel.L("visits_refill_desc");
            item.unitValue=PaintValue;
            item.mayStackItemFunc=(a,b)=>false;
            item.mayActivateSlotItemFunc=HandKit.CanPourRefill;
            item.canActivateSlotItemFunc=HandKit.CanPourRefill;
            item.onActivateSlotItemFunc=HandKit.PourRefill;
            return item;
        }
        private static string NameKey(string id)=>id==WholesaleBuyer?"case_buyer":id==Artisan?"visits_artisan":id==Merchant?"visits_merchant":"visits_collector";
        private static void IntroduceRegular(StoreClient client)
        {
            client.displayName=MarketPanel.L(client.identifier==Merchant?"master_paint_regular":"master_craft_regular");
            client.mainDialogue.SetText(client.displayName,MarketPanel.L(client.identifier==Merchant?"master_paint_greeting":"master_craft_greeting"));
        }
        private static StoreClient Create(string id,bool? regularQuote=null)
        {
            bool regular=regularQuote??((id==Merchant || id==Collector) && Current(id) && Number("regular")==1);
            int visitDay=Day;
            bool supplier=id==Artisan;
            var client=new StoreClient {
                identifier=id,displayName=MarketPanel.L(NameKey(id)),clientFaction="FACTION_LOWER_LEVEL",
                spriteName=SpriteDict.GetRandomScavSpriteName(),CanReturn=false,CanReturnAsBuyer=false,
                clientIntent=supplier?StoreClient.ClientIntent.SELL:StoreClient.ClientIntent.BUY
            };
            bool SameVisit()=>visitDay==Day && Current(id) &&
                ReferenceEquals(PlayerStore.Instance.currentClientInstance?.GetClientBlueprint(),client);
            ModHelper.SetClientSource(client,ModEntry.Id);
            client.mainDialogue.SetText(client.displayName,MarketPanel.L(NameKey(id)+"_talk"));
            if(id==WholesaleBuyer && Current(id) && Number("lineSeat")!=0)SetRouteGreeting(client,Number("lineUnits"));
            if(supplier)
            {
                client.OnDismiss+=()=>{
                    if(ReferenceEquals(PlayerStore.Instance.currentClientInstance?.GetClientBlueprint(),client))
                        departedArtisan=client;
                };
                client.OnArrival+=()=>{
                    if(ReferenceEquals(departedArtisan,client))departedArtisan=null;
                    if(HandKit.ArtisanOpen && Number("seen",-1)!=Day)
                    {
                        Set("seen",Day);Set("next",Day+3);
                        Set("supplierCash",0);Set("blendCargo",HandKit.SupplyTint.ToString());
                        Set("pigmentPairs",HandKit.NetworkRate<=8?4:2);
                        Set("bulkSacks",HandKit.CaseQualified?1:0);
                        Set("lineBundles",StandingLine.Eligible?StandingLine.DeliveryLimit:0);
                    }
                };
                client.mainDialogue.SetEndAction(()=>OfferRefill(client));
                client.onItemSold+=(item,amount)=>{
                    if(item.identifier!=Paint || Number("offered",-1)!=Day || Number("soldRefill",-1)==Day)return;
                    Set("soldRefill",Day);Set("supplierCash",Number("supplierCash")+amount);
                };
            }
            else
            {
                bool AtCounter()=>SameVisit() && !client.isBusinessComplete && Number("arrived",-1)==Day;
                client.noAcceptingContraband=true;
                client.willAcceptItem=item=>HandKit.ArtisanOpen && (!regular || AtCounter()) && (id==Merchant || id==WholesaleBuyer?item.identifier==Paint:
                    (HandKit.HasStockChoice || DailyVisit.HasRefundToday || CrewDesk.HasReleasedBrief) && !AtCounter()?false:
                    CrewDesk.Shopping(client)?CrewDesk.FallbackBuyer(client,item):
                    DailyVisit.AtAlternative(client)?DailyVisit.AcceptsAlternative(client,item):
                    HandKit.ShowingCounterStock(client)?CounterPreference.Accepts(client,item,CounterPreference.Melee):
                    SkinCatalog.Find(ModEntry.State(item)?.SkinId??"")!=null);
                if(id==Collector){CrewDesk.ReconcileWallet();DailyVisit.RestoreOldWithdrawal();}
                client.SetClientBudget(Get("role")==id && Number("day",-1)==Day?Number("left"):0);
                client.OnArrival+=()=>{
                    if(!Current(id) || regular && !SameVisit())return;
                    if(id==Collector && ReferenceEquals(client,departedCollector))departedCollector=null;
                    if(id==Collector || id==WholesaleBuyer)client.SetClientBudget(Number("left"));
                    Set("arrived",Day);
                    if(id==Collector && SameVisit() && Number("referralMisses")>0 && HandKit.CanTakeSuppliedVisit(client))
                        Set("referralMisses",0);
                    AttendanceRevision++;
                    if(id==Collector && WorkerVisit)IntroduceWorker(client);
                    else if(id==Collector)client.mainDialogue.SetText(client.displayName,MarketPanel.L(regular?"master_craft_greeting":"crew_collector_talk")+" "+MarketPanel.L("crew_walkin_budget",client.GetBudget()));
                    if(id==Collector && DailyVisit.AtAlternative(client))client.mainDialogue.SetText(client.displayName,CounterPreference.Terms(DailyVisit.Category,client));
                    if(id==Collector && CrewDesk.Shopping(client))client.mainDialogue.SetText(client.displayName,CounterPreference.Terms(CounterPreference.Tools,client));
                    if(id==WholesaleBuyer)TryCasePickup(client);
                };
                client.onItemBought+=(item,amount)=>{if(Current(id) && (id!=Collector && !regular || AtCounter())){Set("left",client.GetBudget());
                    if(id==Collector){DailyVisit.OrdinaryPurchase(client,item,amount);CrewDesk.NativeSpent(client,item,amount);}
                    if(id==Merchant && item.identifier==Paint)Set("sealedMarks",Number("sealedMarks")+(long)item.unitCount*Marks);}};
            }
            if(id==Collector)
            {
                client.OnDismiss+=()=>{
                    if(!regular || SameVisit())CrewDesk.Depart(client);
                    if(SameVisit())departedCollector=client;
                };
                client.mainDialogue.SetText(client.displayName,MarketPanel.L("crew_collector_talk"));
            }
            if(regular)IntroduceRegular(client);
            if(id==Collector && WorkerVisit)IntroduceWorker(client);
            if(id==Collector)HandKit.AddSlipDialogue(client);
            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }
        private static bool WorkerVisit=>Number("slipIntro",-1)==Day || Number("referralDay",-1)==Day;
        private static void IntroduceWorker(StoreClient client)
        {
            client.displayName=MarketPanel.L("slip_worker");
            string greeting=Number("referralDay",-1)==Day?"slip_referral_greeting":"slip_greeting";
            client.mainDialogue.SetText(client.displayName,MarketPanel.L(greeting)+" "+CounterPreference.Terms(CounterPreference.Melee,client));
        }
        internal static void SetCollectorLeft(int day,int value)
        { if(day==Day && Current(Collector))Set("left",value); }
        internal static void SyncCollector(StoreClient guest)
        { if(guest.identifier==Collector && Current(Collector))Set("left",guest.GetBudget()); }
        internal static bool PresentCollector(StoreClient? guest)=>guest!=null && guest.identifier==Collector &&
            guest!=departedCollector && Current(Collector) && Number("arrived",-1)==Day && !guest.isBusinessComplete;
        internal static int LastEnamelSaleDay()
        {
            int day=Number("day",-1),marks=Number("enamelMarks");
            return Get("role")==Merchant && day>=0 && Number("arrived",-1)==day && marks>0 &&
                Number("enamelPaid")==marks*EnamelBatch.MarkBid ? day : -1;
        }
        internal static int BuyerRate=>Number("professionalRate",12);
        private static bool Current(string id)=>Get("role")==id && Number("day",-1)==Day;
        internal static bool LineBuyerPresent=>Current(WholesaleBuyer) && Number("lineSeat")!=0 && Number("arrived",-1)==Day;
        internal static int LineUnits=>Number("lineUnits");
        private static void SetRouteGreeting(StoreClient buyer,int units)=>
            buyer.mainDialogue.SetText(buyer.displayName,MarketPanel.L("case_line_greeting",units));
        internal static void ScheduleArtisan(StoreClientManager manager)
        {
            if(!HandKit.ArtisanOpen || Day<Number("next") || Number("seen",-1)==Day ||
                manager.clientStack.Any(c=>c.identifier==Artisan))return;
            var supplier=Create(Artisan);
            manager.AddClient(supplier);
            if(manager.clientStack.Contains(supplier))Set("queued",Day);
        }
        internal static int AllocateNormal(StoreClientManager manager,int capacity,int used)
        {
            if(!HandKit.ArtisanOpen)return used;
            AttendanceRevision++;
            int free=capacity-used-(manager.isTodayWantedQueued?1:0);
            Set("allocationDay",Day);Set("ordinaryFree",Math.Max(0,free));
            if(free>0 && CrewDesk.LateSeat(manager))return used+1;
            if(Number("day",-1)==Day)
            {
                var role=Get("role");
                if(free<=0 || (role!=Collector && role!=Merchant && role!=WholesaleBuyer))return used;
                if(Number("arrived",-1)!=Day && !manager.clientStack.Any(c=>c.identifier==role))
                    manager.AddClient(Create(role));
                return Number("arrived",-1)==Day || manager.clientStack.Any(c=>c.identifier==role)?used+1:used;
            }
            Set("day",Day);Set("role","");Set("regular",0);Set("left",0);Set("funded",0);Set("basis",0);
            if(free<=0)return used;
            var display=CoatingDisplay.Read();
            // The introductory client still consumes an available ordinary seat.
            int requested=StandingLine.OrderSize(display);
            bool bulk=requested>0;
            bool paintBuyer=display.Loose>display.Attached;
            bool introduction=!bulk && !paintBuyer && WorkshopOrderBook.HasOwnedKit && !HandKit.HasOrderHistory && Number("slipIntro",-1)<0;
            bool referred=false;
            if(!RNG.Roll(bulk?StandingLine.VisitChance(display):display.Chance) && !introduction && Day!=1)
            {
                if(!display.Sign || display.Loose!=0 || bulk || manager.isTodayWantedQueued ||
                    manager.clientStack.Any(c=>c.identifier==CrewDesk.Pickup || c.identifier==DailyVisit.Pickup) ||
                    !HandKit.CanScheduleSuppliedReferral)return used;
                int missed=Number("referralMisses");
                if(missed<2){Set("referralMisses",missed+1);return used;}
                referred=true;
            }
            string id=paintBuyer?Merchant:Collector;
            if(id==Merchant && display.CaseGrades!=0 && HandKit.CaseQualified)id=WholesaleBuyer;
            bulk=bulk && id==WholesaleBuyer;
            int budget=bulk?StandingLine.PurchasingBudget(requested):display.BaseWallet;
            int rate=HandKit.NetworkRate;
            bool regular=rate==5 && id!=WholesaleBuyer && display.Sign && display.Interest>0 && RNG.Roll(25);
            var buyer=Create(id,regular);
            manager.AddClient(buyer);
            if(!manager.clientStack.Contains(buyer))return used;
            if(referred){Set("referralMisses",0);Set("referralDay",Day);}
            if(introduction)Set("slipIntro",Day);
            if(bulk)SetRouteGreeting(buyer,requested);
            // Preserve the doubled starter wallet, then let the ordinary base catch up to 400.
            if(regular)budget=Math.Max(budget,Math.Min(2*budget,400));
            Set("regular",regular?1:0);
            buyer.SetBudget(budget);
            if(id==Collector && WorkerVisit)IntroduceWorker(buyer);
            Set("professionalRate",rate);
            Set("lineSeat",bulk?1:0);Set("lineSeal",bulk?StandingLine.Seal:0);
            Set("lineGrade",bulk?StandingLine.Grade:0);Set("lineUnits",requested);
            Set("sealedMarks",0);Set("tealMarks",0);Set("reclaimMarks",0);Set("reclaimLots","");
            Set("enamelMarks",0);Set("enamelPaid",0);
            Set("packedRequest",display.GradedMarks);
            Set("caseGrades",display.CaseGrades);
            Set("basis",budget);Set("funded",buyer.GetBudget());Set("left",buyer.GetBudget());Set("role",id);
            return used+1;
        }

        internal static int AttendanceRevision {get;private set;}
        internal static void Describe(CustomUIBuilder card)
        {
            var display=CoatingDisplay.Read();
            string text(string key,params object[] args)=>MarketPanel.L(key,args);
            int chance=StandingLine.OrderSize(display)>0?StandingLine.VisitChance(display):display.Chance;
            card.AddLabel(text("desk_date",Day),"day").AddLabel(text("desk_display_value",display.Attached.ToString("0.##"),display.Loose),"goods");
            card.AddLabel(text("desk_sign",text(display.Sign?"visits_shown":"visits_stored")),"sign_state");
            card.AddLabel(text("desk_forecast",chance),"forecast");
            bool allocated=Number("allocationDay",-1)==Day;
            card.AddLabel(allocated?text("desk_seats",Number("ordinaryFree")):text("desk_before_seats"),"seats");
            bool booked=Current(Collector) || Current(Merchant) || Current(WholesaleBuyer);
            string name=booked?text(Number("regular")==1?(Current(Merchant)?"master_paint_regular":"master_craft_regular"):NameKey(Get("role"))):"";
            if(Current(Collector) && Number("referralDay",-1)==Day)name=text("slip_worker");
            string status=booked?(Number("arrived",-1)==Day?"desk_arrived":"desk_queued"):"desk_no_visit";
            if(!booked && Number("referralMisses")>=2 && display.Sign && display.Loose==0 && HandKit.NetworkRate==12)
            {
                if(allocated && Number("ordinaryFree")==0)status="desk_referral_full";
                else if(!HandKit.CanScheduleSuppliedReferral)status="desk_referral_unavailable";
                else if(!allocated)status="desk_referral_pending";
            }
            card.AddLabel(text(status,name),"actual");
            if(booked)card.AddLabel(text("visits_wallet",Number("funded"),Number("left")),"wallet");
            int next=Number("next",-1);
            card.AddLabel(next>Day?text("visits_next",next):text(Number("queued",-1)==Day?"visits_today":"visits_next_open"),"supplier");

        }
    }

    internal static partial class HandKit
    {
        internal static bool CanPourRefill(GameItem item,GameInventory inventory,SlotMarker slot)=>
            ArtisanOpen && item.identifier==WorkshopVisitors.Paint && item.unitCount==1 &&
            inventory==WorkshopInventory.Main && item.parentInventory==inventory &&
            GeneralHelper.IsItemOwned(item) && item.MayRemove() && !Transactions.IsQuoted(item) &&
            HandKitStock.Read(tickets.Tin,out var tin) && tin.AdjustTeal(WorkshopVisitors.Marks,out _);
        internal static void PourRefill(GameItem item,GameInventory inventory,SlotMarker slot)
        {
            if(!CanPourRefill(item,inventory,slot) || !HandKitStock.Read(tickets.Tin,out var tin) ||
                !tin.AdjustTeal(WorkshopVisitors.Marks,out string next) || !((GameGridInventory)inventory).Expel(item))return;
            tickets.Tin=next;
            item.Destroy();
        }
    }

    [HarmonyPatch(typeof(StoreClientManager),"HandleNormalClient")]
    internal static class OrdinaryCoatingSeat
    {
        internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var code=instructions.ToList();
            // Join the actual filler path after intro exclusions, before subtracting certificate seats.
            var site=Enumerable.Range(0,code.Count-2).Single(i=>code[i].opcode==OpCodes.Ldloc_0 &&
                code[i+1].opcode==OpCodes.Ldloc_1 && code[i+2].opcode==OpCodes.Sub);
            for(int i=0;i<code.Count;i++)
            {
                if(i!=site){yield return code[i];continue;}
                yield return new CodeInstruction(OpCodes.Ldarg_0).MoveLabelsFrom(code[i]);
                yield return new CodeInstruction(OpCodes.Ldloc_0);
                yield return new CodeInstruction(OpCodes.Ldloc_1);
                yield return new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(WorkshopVisitors),"AllocateNormal"));
                yield return new CodeInstruction(OpCodes.Stloc_1);
                yield return code[i];
            }
        }
    }
}
