using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CsSkin.Core;

namespace CsSkin.Mod
{
    // A returnable transit case contains four four-mark tins. Its seal survives native inventory moves.
    internal sealed class TradeCase
    {
        internal const string Id="cs_skin_teal_transit_case",Sprite="teal_transit_rack";
        internal const int Standard=1,Commercial=2,Capacity=4,Deposit=4,Feed=24;
        internal const int Concentrate=4;
        internal static int Limit(int grade)=>grade==Concentrate?12:Capacity;
        internal static string GradeKey(int grade)=>grade==Concentrate?"case_concentrate":grade==Commercial?"case_commercial":"case_standard";
        private const string Seal="cs_skin_case_seal",Prefix="cs_skin:case/";
        internal readonly GameItem Item;
        internal readonly int Number,Grade,Tins,Minimum,Basis;
        internal int Bid=>Price(Grade);
        internal int CostOf(int count)=>count==Tins?Basis:(int)((long)Basis*count/Tins);
        internal static int Price(int grade)=>grade==Concentrate?600:grade==Commercial?60:24;
        internal static int Binder(int grade)=>grade==Commercial?8:4;
        internal static int Power(int grade)=>4;
        private static Dictionary<string,string> Data=>PlayerStore.Instance.ModData();
        private static string Key(int n)=>Prefix+n.ToString(CultureInfo.InvariantCulture);
        private TradeCase(GameItem item,int n,int grade,int tins,int minimum,int basis)
        {Item=item;Number=n;Grade=grade;Tins=tins;Minimum=minimum;Basis=basis;}
        internal static int Get(string key,int missing=0)=>Data.TryGetValue(Prefix+key,out var raw) && int.TryParse(raw,out int n)?n:missing;
        internal static void Put(string key,int n)
        {
            string text=n.ToString(CultureInfo.InvariantCulture);
            if(Data.TryGetValue(Prefix+key,out var old) && old==text)return;
            Data[Prefix+key]=text;HandKit.CaseStockChanged();
        }
        internal static TradeCase? Read(GameItem item)
        {
            if(item==null || item.identifier!=Id || !PlayerStore.HasInstance || item.unitCount!=1)return null;
            int n=item.GetTagReadonly(Seal)?.GetInt()??0;
            if(n<=0 || !Data.TryGetValue(Key(n),out var raw))return null;
            var f=raw.Split('/');
            if(f.Length!=4 || !int.TryParse(f[0],out int grade) || (grade!=Standard && grade!=Commercial && grade!=Concentrate) ||
                !int.TryParse(f[1],out int qty) || qty<0 || qty>Limit(grade) || !int.TryParse(f[2],out int min) || min<0 ||
                !int.TryParse(f[3],out int basis) || basis<0 || qty==0 && basis!=0)return null;
            return new TradeCase(item,n,grade,qty,min,basis);
        }
        internal void Write(int grade,int tins,int minimum,int basis)
        {
            Data[Key(Number)]=FormattableString.Invariant($"{grade}/{tins}/{minimum}/{basis}");
            HandKit.CaseStockChanged();
        }
        internal string Label()
        {
            string single=Minimum>0?MarketPanel.L("case_single_floor",Minimum):MarketPanel.L("case_single_off");
            string standing=Number==StandingLine.Seal?MarketPanel.L("case_repeat_floor",StandingLine.Minimum):MarketPanel.L("case_repeat_off");
            return MarketPanel.L(Grade==Concentrate?"case_concentrate_lot":"case_lot",Number,MarketPanel.L(GradeKey(Grade)),
                Tins,Basis,single,Deposit,standing);
        }
        internal static GameItem Create()
        {
            var item=ItemDirectory.CreateEmptyItem(Id).SetSpriteAndShapeFromMod(ModEntry.Id,Sprite);
            item.name=MarketPanel.L("case_name");item.shortDescription=MarketPanel.L("case_desc");item.unitValue=0;
            item.mayStackItemFunc=(a,b)=>false;
            item.mayActivateSlotItemFunc=(i,g,s)=>HandKit.ArtisanOpen && GeneralHelper.IsItemOwned(i);
            item.canActivateSlotItemFunc=item.mayActivateSlotItemFunc;
            item.onActivateSlotItemFunc=(i,g,s)=>{if(HandKit.ArtisanOpen && GeneralHelper.IsItemOwned(i))HandKit.CaseCard(i);};
            return item;
        }
        internal static List<TradeCase> Shelf()=>SaleCases().OrderBy(c=>c.Number).ToList();
        internal static bool Available(GameItem item)=>item.parentInventory==WorkshopInventory.Main && SaleCases().Any(c=>c.Item==item);
        private static IEnumerable<TradeCase> SaleCases()
        {
            var floor=WorkshopInventory.Main;
            if(floor==null || EmporiumEntry.Instance?.showcaseElement==null)yield break;
            var seen=new HashSet<int>();
            foreach(var i in EmporiumEntry.Instance.showcaseElement.childItems)
                if(Read(i) is TradeCase sample)seen.Add(sample.Number);
            foreach(var i in floor.childItems)
                if(i.parentInventory==floor && Read(i) is TradeCase c && GeneralHelper.IsItemOwned(i) && !i.isDebugMenu &&
                    i.MayRemove() && !Transactions.IsQuoted(i) && seen.Add(c.Number))yield return c;
        }
        internal static bool Pack(int grade,TradeCase? empty,int basis,int quantity=Capacity)
        {
            var floor=WorkshopInventory.Main;
            if(floor==null)return false;
            if(empty==null)
            {
                int n=Get("sequence");
                if(n==int.MaxValue || PlayerStore.Instance.playerCash<Deposit)return false;
                var item=ModHelper.SpawnItem(Id);
                if(item==null || item.identifier!=Id)return false;
                item.ModifyTag(Seal,t=>t.Enable().SetInt(n+1),false);
                ModHelper.SetItemOwnerShip(item,true);
                if(GraphUtils.TryAcceptAll(floor,item,1)!=0){if(item.parentInventory==null)item.Destroy();return false;}
                Put("sequence",n+1);empty=new TradeCase(item,n+1,grade,0,0,0);
                PlayerStore.Instance.playerCash-=Deposit;
            }
            empty.Write(grade,quantity,0,basis);return true;
        }
        internal bool Refund()
        {
            if(Tins!=0 || PlayerStore.Instance.playerCash>int.MaxValue-Deposit || !WorkshopInventory.Main.Expel(Item))return false;
            Data.Remove(Key(Number));PlayerStore.Instance.playerCash+=Deposit;Item.Destroy();return true;
        }
        internal static void Invoice(int day,string lots,int tins,int gross,int cost,int remaining,int rate=12)
        {
            Put("receiptRate",rate);
            WorkshopRank.Paid(Data,day,gross-EnamelBatch.Fee(gross,rate)-cost,true);
            Data[Prefix+"receipt"]=FormattableString.Invariant($"{day}|{lots}|{tins}|{gross}|{EnamelBatch.Fee(gross,rate)}|{cost}|{gross-EnamelBatch.Fee(gross,rate)-cost}|{remaining}");
        }
        internal static string[] Receipt()=>Data.TryGetValue(Prefix+"receipt",out var raw)?raw.Split('|'):Array.Empty<string>();
    }

    internal static partial class WorkshopVisitors
    {
        internal const string WholesaleBuyer="cs_skin_paint_wholesaler";
        internal static bool HasSack(StoreClient? guest)=>guest!=null && guest.identifier==Artisan && guest==CounterGuest && Number("bulkSacks")==1;
        internal static bool BuySack(StoreClient? guest)
        {
            if(!HasSack(guest) || !HandKit.CaseQualified || TradeCase.Get("feed")!=0 || PlayerStore.Instance.playerCash<TradeCase.Feed)return false;
            Set("bulkSacks",0);Set("supplierCash",Number("supplierCash")+TradeCase.Feed);
            PlayerStore.Instance.playerCash-=TradeCase.Feed;TradeCase.Put("feed",16);TradeCase.Put("feedCost",TradeCase.Feed);return true;
        }
        private static StoreClient? seenWholesaler;
        internal static void CheckCasePickup()
        {
            if(!HeatRuntime.Ready || !PlayerStore.HasInstance){seenWholesaler=null;return;}
            var guest=PlayerStore.Instance.currentClientInstance?.GetClientBlueprint();
            if(guest?.identifier!=WholesaleBuyer){seenWholesaler=null;return;}
            if(guest==seenWholesaler || Number("arrived",-1)!=Day)return;
            seenWholesaler=guest;TryCasePickup(guest);
        }
        internal static bool WholesaleCounter=>PlayerStore.Instance.storeState==PlayerStore.StoreState.OPEN &&
            PlayerStore.Instance.currentClientInstance?.GetClientBlueprint() is StoreClient buyer &&
            buyer.identifier==WholesaleBuyer && !buyer.isBusinessComplete && Current(WholesaleBuyer) &&
            Number("arrived",-1)==Day && Number("casePaidDay",-1)!=Day;
        internal static int TinBid(int grade)=>TradeCase.Price(grade)+(Day%2==0?0:2);
        internal static int SubstituteUnits(StoreClient? buyer,TradeCase alternate)
        {
            if(buyer==null || buyer!=PlayerStore.Instance.currentClientInstance?.GetClientBlueprint() ||
                buyer.identifier!=WholesaleBuyer || buyer.isBusinessComplete || !LineBuyerPresent ||
                Number("casePaidDay",-1)==Day || PlayerStore.Instance.storeState!=PlayerStore.StoreState.OPEN ||
                alternate.Number==Number("lineSeal") || alternate.Grade!=Number("lineGrade") || alternate.Minimum<=0 ||
                alternate.Minimum>TinBid(alternate.Grade))return 0;
            var shelf=TradeCase.Shelf();
            if(StandingLine.Seal==Number("lineSeal") && StandingLine.Grade==Number("lineGrade") &&
                StandingLine.Minimum<=TinBid(StandingLine.Grade) && shelf.Any(c=>c.Number==StandingLine.Seal &&
                    c.Grade==StandingLine.Grade && c.Tins>0))return 0;
            var current=shelf.FirstOrDefault(c=>c.Item==alternate.Item && c.Grade==alternate.Grade &&
                c.Minimum==alternate.Minimum && c.Tins==alternate.Tins);
            return current==null?0:Math.Min(current.Tins,Math.Min(LineUnits,buyer.GetBudget()/TinBid(current.Grade)));
        }
        internal static int ListedUnits(GameItem item)
        {
            var buyer=PlayerStore.Instance.currentClientInstance?.GetClientBlueprint();
            if(buyer==null || !WholesaleCounter)return 0;
            return PickupPlan(buyer.GetBudget(),null,item).Where(p=>p.Lot.Item==item).Sum(p=>p.Tins);
        }
        private static List<(TradeCase Lot,int Tins)> PickupPlan(int wallet,TradeCase? substitute,GameItem? listing=null)
        {
            int units=0,gross=0;
            var pickups=new List<(TradeCase Lot,int Tins)>();
            foreach(var c in TradeCase.Shelf())
            {
                int bid=TinBid(c.Grade);
                bool standing=c.Number==StandingLine.Seal && c.Grade==StandingLine.Grade;
                int minimum=standing?StandingLine.Minimum:c.Minimum;
                if(c.Item==listing && minimum==0)minimum=bid;
                bool bulk=Number("lineSeat")!=0;
                bool selects=substitute!=null?c.Item==substitute.Item:
                    !bulk || (standing && c.Number==Number("lineSeal") && c.Grade==Number("lineGrade"));
                if(!selects ||
                    (Number("caseGrades")&c.Grade)==0 || minimum<=0 || bid<minimum)continue;
                int limit=bulk?Number("lineUnits"):TradeCase.Capacity;
                int count=Math.Min(limit-units,Math.Min(c.Tins,(wallet-gross)/bid));
                if(count<=0)continue;
                pickups.Add((c,count));units+=count;gross+=count*bid;
            }
            return pickups;
        }
        internal static void TryCasePickup(StoreClient? buyer,TradeCase? substitute=null)
        {
            if(buyer==null || buyer.identifier!=WholesaleBuyer || buyer!=PlayerStore.Instance.currentClientInstance?.GetClientBlueprint() ||
                buyer.isBusinessComplete || !HandKit.ArtisanOpen || PlayerStore.Instance.storeState!=PlayerStore.StoreState.OPEN ||
                !Current(WholesaleBuyer) || Number("arrived",-1)!=Day || Number("casePaidDay",-1)==Day)return;
            int wallet=buyer.GetBudget(),gross=0,units=0,cost=0;
            if(substitute!=null && SubstituteUnits(buyer,substitute)==0)return;
            var pickups=PickupPlan(wallet,substitute);
            foreach(var p in pickups)
            {
                units+=p.Tins;gross+=p.Tins*TinBid(p.Lot.Grade);cost+=p.Lot.CostOf(p.Tins);
            }
            int rate=BuyerRate;
            if(units==0 || (long)PlayerStore.Instance.playerCash+gross-EnamelBatch.Fee(gross,rate)>int.MaxValue)return;
            string lots=string.Join(", ",pickups.Select(p=>FormattableString.Invariant($"#{p.Lot.Number} × {p.Tins}")));
            foreach(var p in pickups)
            {
                int left=p.Lot.Tins-p.Tins;
                p.Lot.Write(p.Lot.Grade,left,left==0?0:p.Lot.Minimum,p.Lot.Basis-p.Lot.CostOf(p.Tins));
            }
            buyer.ModBudget(-gross);Set("left",buyer.GetBudget());Set("casePaidDay",Day);
            PlayerStore.Instance.playerCash+=gross-EnamelBatch.Fee(gross,rate);
            TradeCase.Invoice(Day,lots,units,gross,cost,buyer.GetBudget(),rate);
            if(pickups.Any(p=>p.Lot.Grade==TradeCase.Commercial))TradeCase.Put("commercialReceipt",1);
            PlayerStore.Instance.AddNightLog(MarketPanel.L("case_paid",units,gross,gross-EnamelBatch.Fee(gross,rate)));
        }
    }

    internal static partial class HandKit
    {
        internal static bool CaseQualified=>ArtisanOpen && EnamelBatch.Read(tickets).TradeProgress(tickets)>=8;
        private static void AddCaseDesk(CustomUIBuilder b,EnamelBatch batch)
        {
            if(CaseQualified)b.AddButton(L("case_title"),()=>CaseDesk());
            else b.AddLabel(L("case_unlock",batch.TradeProgress(tickets)));
        }
        private static bool CanPackCase(int grade,out string booked,out TradeCase? empty)
        {
            booked="";empty=TradeCase.Shelf().FirstOrDefault(c=>c.Tins==0 && c.Number!=StandingLine.Seal);
            return CaseQualified && CounterFree() && WorkshopOrderBook.HasOwnedKit && LoopMixer.Get("installed")==1 &&
                LoopMixer.Get("reference")>0 && TradeCase.Get("feed")==16 && !WorkshopTicket.HoldsDailyBench(tickets) &&
                tickets.Cash>=TradeCase.Binder(grade)+TradeCase.Power(grade)+(empty==null?TradeCase.Deposit:0) &&
                HandKitStock.Read(tickets.Tin,out var tin) && tin.TryReserve(tickets.Day,1,0,out booked);
        }
        private static bool PackCase(int grade)
        {
            int processing=TradeCase.Binder(grade)+TradeCase.Power(grade);
            if(!CanPackCase(grade,out var booked,out var empty) || !TradeCase.Pack(grade,empty,TradeCase.Get("feedCost")+processing))return false;
            TradeCase.Put("feed",0);TradeCase.Put("feedCost",0);tickets.Tin=booked;
            PlayerStore.Instance.playerCash-=processing;return true;
        }
        private static void CaseDesk(string message="")
        {
            if(!CaseQualified)
            {
                if(passiveRefresh)businessPages[29].Close();
                return;
            }
            var b=BeginBusiness(29,"case_title",L(StandingLine.Installed?"case_concentrate":"case_commercial"),L("sheet_dispatch",TradeCase.Shelf().Count,StandingLine.Bundles,tickets.Cash),TradeCase.Sprite);
            if(message!="")b.AddLabel(L(message));
            var guest=WorkshopVisitors.CounterGuest;int day=tickets.Day;
            var buyer=PlayerStore.Instance.currentClientInstance?.GetClientBlueprint();
            if(buyer?.identifier==WorkshopVisitors.WholesaleBuyer && !buyer.isBusinessComplete)
            {
                if(WorkshopVisitors.LineBuyerPresent)
                    b.AddLabel(L("case_line_bid",WorkshopVisitors.TinBid(TradeCase.Concentrate),WorkshopVisitors.LineUnits,buyer.GetBudget()));
                else b.AddLabel(L("case_wallet",buyer.GetBudget(),WorkshopVisitors.TinBid(TradeCase.Standard),WorkshopVisitors.TinBid(TradeCase.Commercial)));
            }
            bool Live()=>businessPages[29].Builder==b && b.Handle.IsVisible && tickets.Day==day &&
                businessPages[29].Seen==DeskRevision() && CaseQualified;
            b.AddLabel(L("case_supply",TradeCase.Get("feed"),WorkshopVisitors.HasSack(guest)?16:0,TradeCase.Feed));
            b.AddButton(L("case_buy"),()=>{if(Live()){WorkshopVisitors.BuySack(guest);CaseDesk();}});
            b.Last.SetInteractable(WorkshopVisitors.HasSack(guest) && TradeCase.Get("feed")==0 && tickets.Cash>=TradeCase.Feed);
            if(LoopMixer.Get("installed")==0 || LoopMixer.Get("reference")==0)b.AddLabel(L("case_equipment"));
            foreach(int grade in new[]{TradeCase.Standard,TradeCase.Commercial})
            {
                string name=L(grade==TradeCase.Standard?"case_standard":"case_commercial");
                b.AddLabel(L("case_recipe",name,TradeCase.Binder(grade),TradeCase.Power(grade),TradeCase.Price(grade),TradeCase.Deposit));
                b.AddButton(L("case_pack",name),()=>{if(Live())CaseDesk(PackCase(grade)?"":"case_wait");});
                b.Last.SetInteractable(CanPackCase(grade,out _,out _));
            }
            b.AddLabel(L("case_instruction"));
            b.AddLabel(L("case_display_space"));
            AddLineDesk(b,Live);
            foreach(var c in TradeCase.Shelf())b.AddButton(c.Label(),()=>{if(Live())CaseCard(c.Item);});
            var receipt=TradeCase.Receipt();
            if(receipt.Length==8)
            {
                int gross=int.Parse(receipt[3],CultureInfo.InvariantCulture);
                b.AddLabel(L("case_receipt",receipt)).AddLabel(FeeLine(gross,gross,TradeCase.Get("receiptRate",12),int.Parse(receipt[5],CultureInfo.InvariantCulture)));
            }
            b.AddButton(L("close"),b.Handle.Close,"workshop_close").ShowBusiness(29);
            businessPages[29].Observe(()=>CaseDesk());
        }
        private static string? caseFloorDraft;
        private static (int desk,bool owned,bool available,int rate) lastCaseLabel;
        private static int caseRevision;
        private static int CaseLabelRevision(GameItem item)
        {
            var now=(DeskRevision(),item!=null && GeneralHelper.IsItemOwned(item),item!=null && TradeCase.Available(item),
                WorkshopVisitors.WholesaleCounter?WorkshopVisitors.BuyerRate:NetworkRate);
            if(!now.Equals(lastCaseLabel)){lastCaseLabel=now;caseRevision++;}
            return caseRevision;
        }
        internal static void CaseCard(GameItem item)
        {
            var c=TradeCase.Read(item);
            if(!ArtisanOpen || c==null)return;
            if(!passiveRefresh)caseFloorDraft=null;
            var b=caseLabel.Open("case_name",514,430,true);
            BusinessSpecimen(b,caseLabel.Pins,TradeCase.Sprite,null,null);
            int day=tickets.Day;
            bool line=c.Number==StandingLine.Seal;
            int minimum=line?StandingLine.Minimum:c.Minimum;
            b.AddLabel(L("case_seal",c.Number),"seal").AddLabel(L(TradeCase.GradeKey(c.Grade)),"grade")
                .AddLabel(L("case_load",c.Tins,TradeCase.Limit(c.Grade)),"load")
                .AddLabel(L(line?"case_standing":c.Minimum>0?"case_listed":"case_held"),"listing")
                .AddLabel(minimum>0?L("case_price_tag",minimum):L("case_no_floor"),"floor")
                .BeginScroll(230);
            bool available=TradeCase.Available(item);
            bool Live()=>caseLabel.Builder==b && b.Handle.IsVisible && day==tickets.Day && caseLabel.Seen==CaseLabelRevision(item) &&
                CaseQualified && TradeCase.Shelf().Any(x=>
                x.Item==item && (StandingLine.Seal==c.Number)==line && x.Tins==c.Tins && x.Grade==c.Grade && x.Minimum==c.Minimum);
            if(available && c.Tins>0)
            {
                int gross=c.Tins*WorkshopVisitors.TinBid(c.Grade);
                b.AddLabel(L("sheet_estimate",FeeLine(gross,gross,WorkshopVisitors.WholesaleCounter?WorkshopVisitors.BuyerRate:NetworkRate,c.Basis)));
                int units=WorkshopVisitors.ListedUnits(item);
                if(units>0 && units<c.Tins)
                {
                    int partialGross=units*WorkshopVisitors.TinBid(c.Grade);
                    b.AddLabel(L("case_load",units,c.Tins)+" · "+L("sheet_estimate",
                        FeeLine(partialGross,partialGross,WorkshopVisitors.BuyerRate,c.CostOf(units))));
                }
            }
            if(available && StandingLine.Installed)AddLineCase(b,c,Live);
            if(!available)b.AddLabel(L("case_sample"));
            else if(c.Number==StandingLine.Seal)b.AddLabel(L("case_line_reserved"));
            else if(c.Tins>0)
            {

                var visitor=PlayerStore.Instance.currentClientInstance?.GetClientBlueprint();
                int units=WorkshopVisitors.SubstituteUnits(visitor,c);
                if(units>0)
                {
                    int wallet=visitor!.GetBudget();
                    int gross=units*WorkshopVisitors.TinBid(c.Grade);
                    b.AddLabel(L("sheet_estimate",FeeLine(gross,gross,WorkshopVisitors.BuyerRate,c.CostOf(units))));
                    b.AddButton(L("case_substitute",c.Number,units,units*WorkshopVisitors.TinBid(c.Grade)),()=>{
                        if(!Live())return;
                        if(visitor.GetBudget()==wallet && WorkshopVisitors.SubstituteUnits(visitor,c)==units)
                            WorkshopVisitors.TryCasePickup(visitor,c);
                        CaseCard(item);
                    });
                }
                void ListAt(int minimum)
                {
                    if(!Live())return;
                    c.Write(c.Grade,c.Tins,minimum,c.Basis);
                    WorkshopVisitors.TryCasePickup(PlayerStore.Instance.currentClientInstance?.GetClientBlueprint());CaseCard(item);
                }
                foreach(int price in new[]{c.Bid,c.Bid+2})
                    b.AddButton(L("case_list",price),()=>ListAt(price));
                string input=caseFloorDraft??(c.Minimum==0?c.Bid:c.Minimum).ToString(CultureInfo.InvariantCulture);
                void Edit(string value){if(caseLabel.Builder==b)caseFloorDraft=input=value;}
                b.AddLabel(L("case_custom_hint"),"case_floor_note")
                    .AddInput(L("case_custom_hint"),input,Edit,"case_floor_input",Edit)
                    .AddButton(L("case_custom_list"),()=>{
                        if(int.TryParse(input,NumberStyles.None,CultureInfo.InvariantCulture,out int price) && price>0)ListAt(price);
                        else b.Handle.Get("case_floor_note")?.SetText(L("case_custom_hint"));
                    });
                if(c.Minimum>0)b.AddButton(L("case_unlist"),()=>{if(Live()){c.Write(c.Grade,c.Tins,0,c.Basis);CaseCard(item);}});
            }
            else b.AddButton(L("case_refund",TradeCase.Deposit),()=>{if(Live() && c.Refund()){b.Handle.Close();CaseDesk();}});
            b.AddLabel(c.Label()).AddLabel(L("case_instruction")).AddLabel(L("case_display_space"));
            b.End().AddButton(L("case_title"),()=>{b.Handle.Close();CaseDesk();},"back")
                .AddButton(L("close"),b.Handle.Close,"close");
            FinishDesk(b,"case");
            DrawCaseLoad(b,c.Tins,TradeCase.Limit(c.Grade));
            caseLabel.Observe(()=>{
                if(item==null || !GeneralHelper.IsItemOwned(item) || TradeCase.Read(item)==null)caseLabel.Close();
                else CaseCard(item);
            },CaseLabelRevision(item),()=>CaseLabelRevision(item));
        }
    }
}
