using System;
using System.Collections.Generic;
using System.Linq;
using CsSkin.Core;

namespace CsSkin.Mod
{
    internal static class CrewDesk
    {
        internal const string Pickup="cs_skin_crew_pickup";
        private static Dictionary<string,string> Data=>PlayerStore.Instance.ModData();
        private static int Day=>StoreStation.GetDayCounter();
        private static StoreClient? Guest=>PlayerStore.Instance.currentClientInstance?.GetClientBlueprint();
        internal static bool AtCounter=>WorkshopVisitors.PresentCollector(Guest) || Guest?.identifier==Pickup && !Guest.isBusinessComplete;
        private static CrewOrder? Current=>PlayerStore.HasInstance && HeatRuntime.Ready && Data.TryGetValue(CrewOrder.Key,out var raw)?CrewOrder.Read(raw):null;
        internal static CrewOrder? Booking=>Current is CrewOrder o && !o.Closed && !o.Declined?o:null;
        private static void Save(CrewOrder order)
        {
            string? previous=Booking?.Proof;
            Data[CrewOrder.Key]=order.Encode();
            if(previous!=Booking?.Proof)HandKit.CrewBookingChanged();
        }
        private const string DepositNote="cs_skin:crew_deposit_outcome_v1";
        private static void RecordDeposit(CrewOrder o,bool applied)
        {
            if(o.Escrow>0)Data[DepositNote]=o.Proof+"|"+(applied?"applied":"released")+"|"+o.Escrow;
        }
        private static void ShowDeposit(CustomUIBuilder b,CrewOrder o)
        {
            if(!Data.TryGetValue(DepositNote,out var raw))return;
            var fields=raw.Split('|');
            if(fields.Length==3 && fields[0]==o.Proof && (fields[1]=="applied" || fields[1]=="released") &&
                int.TryParse(fields[2],out int amount) && amount>0)b.AddLabel(L("deposit_"+fields[1],amount));
        }
        private static string L(string key,params object[] args)=>MarketPanel.L("crew_"+key,args);
        private static bool Here(CrewOrder o,StoreClient? g)=>g!=null && !g.isBusinessComplete && o.Arrived==Day &&
            (g.identifier==Pickup || !o.Remote && o.Due==o.Signed && WorkshopVisitors.PresentCollector(g));
        private static void Funds(StoreClient? g,int value)
        {
            if(g==null)return;
            g.SetClientBudget(value);
            WorkshopVisitors.SyncCollector(g);
        }
        internal static void NativeSpent(StoreClient g,GameItem item,int paid)
        {
            var o=Current;
            if(o!=null && !o.Closed && o.Arrived==Day && ReferenceEquals(Guest,g) &&
                (g.identifier==Pickup || g.identifier==WorkshopVisitors.Collector && !o.Remote && o.Signed==o.Due))
            {
                o.Wallet=g.GetBudget();o.NativePaid+=paid;
                o.NativeLots+=(o.NativeLots.Length==0?"":",")+item.uniqueId;
                Save(o);
            }
        }
        internal static bool HasReleasedBrief=>Current is CrewOrder o && o.Declined && !o.Closed && o.Arrived==Day;
        internal static bool Shopping(StoreClient g)=>Current is CrewOrder o && !o.Closed && o.Declined && ReferenceEquals(Guest,g) && Here(o,g);
        internal static bool FallbackBuyer(StoreClient g,GameItem i)=>Shopping(g) && CounterPreference.Accepts(g,i,CounterPreference.Tools);
        internal static StoreClient CreatePickup()
        {
            var order=Recover();
            var g=new StoreClient{identifier=Pickup,displayName=order?.Remote==false?MarketPanel.L("visits_collector"):L("name"),clientFaction="FACTION_LOWER_LEVEL",
                spriteName=string.IsNullOrEmpty(order?.Portrait)?SpriteDict.GetRandomScavSpriteName():order!.Portrait,clientIntent=StoreClient.ClientIntent.BUY,
                CanReturn=false,CanReturnAsBuyer=false,noAcceptingContraband=true};
            ModHelper.SetClientSource(g,ModEntry.Id);
            g.SetClientBudget(order?.Wallet??0);
            g.willAcceptItem=i=>FallbackBuyer(g,i);
            g.mainDialogue.SetText(g.displayName,L("talk"));
            g.OnArrival+=()=>{
                var o=Current;
                if(o==null || o.Closed || o.Due>Day)return;
                o.Arrived=Day;
                if(Day>o.Due)Release(o,g);
                Save(o);
            };
            g.onItemBought+=(i,p)=>NativeSpent(g,i,p);
            g.OnDismiss+=()=>Depart(g);
            g.AddBasicDialog();g.CompleteClientCreation(false);return g;
        }
        internal static void Depart(StoreClient g)
        {
            var o=Recover();
            if(o==null || o.Closed || o.Arrived!=Day || o.Due>Day)return;
            if(Guest!=null && !ReferenceEquals(g,Guest))return;
            if(g.identifier!=Pickup && (g.identifier!=WorkshopVisitors.Collector || o.Remote || o.Due!=o.Signed))return;
            Release(o,g);o.Closed=true;Save(o);
        }
        internal static void Queue(StoreClientManager manager)
        {
            if(!HandKit.ArtisanOpen)return;
            var o=Recover();
            if(o==null || o.Closed || o.Due>Day || o.Arrived==Day || manager.clientStack.Any(g=>g.identifier==Pickup))return;
            if(Day>o.Due+1 || o.Arrived>=0 && o.Arrived<Day){Release(o,null);o.Closed=true;Save(o);return;}

        }
        internal static bool LateSeat(StoreClientManager manager)
        {
            var o=Current;
            if(o==null || Day!=o.Due+1 || PlayerStore.Instance.futurStoreClientIdQueue.Contains(Pickup))return false;
            if(o.Arrived==Day || manager.clientStack.Any(c=>c.identifier==Pickup))return true;
            if(o.Closed || o.Arrived>=0)return false;
            var buyer=CreatePickup();
            manager.AddClient(buyer);
            return manager.clientStack.Contains(buyer);
        }
        private static int PreferenceBonus(int due)=>Sapphire(due)?CrewOrder.SapphireBonus:CrewOrder.CoolBonus;
        private static bool Sapphire(int due)
        {
            var h=HeatRuntime.Current;
            var article=StoreStation.Instance.storeEventManager.GetActiveEvent(StationHeatEvent.Id);
            return h!=null && article!=null && article.startDay==h.CycleStartDay && h.Selector.SkinId=="sapphire" &&
                h.Multiplier>1 && due>=h.CycleStartDay && due<h.NextDay;
        }
        private static bool Eligible(GameItem i)
        {
            var grid=WorkshopInventory.Main;
            return i.parentInventory==grid && i.unitCount==1 && i.uniqueId>0 && !i.isDebugMenu && i.MayRemove() &&
                GeneralHelper.IsItemOwned(i) && !StolenHelper.IsStolenItem(i) && !ContrabandHelper.IsContraband(i) &&
                !Transactions.IsQuoted(i) && !i.IsTag("IMPORTANT_TAG") && !i.IsTag(GeneralHelper.DISPLAY_ONLY_TAG) && !WorkshopOrderBook.Protected(i) && i.FindAllChildItems().Count==0 &&
                (i.IsTag("MELEE_WEAPON") || i.IsTag("TOOL")) && !HandKit.CrewHeld(i);
        }
        private static GameItem[] Stock()=>WorkshopInventory.Main.childItems.Where(Eligible)
            .OrderBy(i=>i.uniqueId).ToArray();
        private static bool Coated(GameItem i)=>SkinCatalog.Find(ModEntry.State(i)?.SkinId??"")!=null;
        private static int Price(GameItem i,bool bare)
        {
            bool saved=Pricing.Bypass;
            try{if(bare)Pricing.Bypass=true;return (int)Math.Min(int.MaxValue,Math.Max(0,bare?i.GetCurrentValue(false,false,false,false,0):i.GetNegociatedValue()));}
            finally{Pricing.Bypass=saved;}
        }
        private static bool Match(CrewOrder o,GameItem i)
        {
            string? id=ModEntry.State(i)?.SkinId;
            return o.Sapphire?id=="sapphire":id=="sapphire" || id==BoxCutterTreatment.Finish;
        }
        private static void Release(CrewOrder o,StoreClient? g)
        {
            RecordDeposit(o,false);
            o.Declined=true;o.Wallet+=o.Escrow;o.Escrow=0;
            Funds(g,o.Wallet);
            if(g!=null)g.mainDialogue.SetText(g.displayName,CounterPreference.Terms(CounterPreference.Tools,g));
        }
        internal static void ReconcileWallet()=>Recover();
        internal static bool OwnsCounterWallet=>Current is CrewOrder o && !o.Closed && !o.Remote && o.Signed==Day;
        private static CrewOrder? Recover()
        {
            var o=Current;
            if(o==null || o.Closed || o.Gross==0)return o;
            if(!WorkshopReceipts.Delivered(Data,o.Proof))return o;
            Finish(o,Here(o,Guest)?Guest:null);
            return o;
        }
        private static void Finish(CrewOrder o,StoreClient? g)
        {
            if(Current?.Encode()!=o.Encode())return;
            int net=o.Gross-o.Fee;
            int next=checked(PlayerStore.Instance.playerCash+net);
            RecordDeposit(o,true);
            o.Wallet=o.LeftBefore-o.Gross;o.Escrow=0;o.Closed=true;
            Save(o);PlayerStore.Instance.playerCash=next;
            if(!o.Declined && (o.Pieces.Length==0 || Data.ContainsKey("cs_skin:crew_bare_basis")))
            {
                int bare=Data.TryGetValue("cs_skin:crew_bare_basis",out var cost) && int.TryParse(cost,out int amount)?amount:0;
                WorkshopRank.Paid(Data,Day,net-o.Cost-bare,o.Prepared && o.Count>o.Pieces.Split(new[]{','},StringSplitOptions.RemoveEmptyEntries).Length);
            }
            if(!o.Remote && o.Signed==o.Due)WorkshopVisitors.SetCollectorLeft(o.Signed,o.Wallet);
            Funds(g,o.Wallet);
        }
        private static bool Available(CrewOrder? o)=>o==null || o.Closed && o.Signed<Day && o.Arrived<Day;
        internal static bool FreeTomorrow()
        {
            var store=PlayerStore.Instance;
            int countdown=store.storeState==PlayerStore.StoreState.MORNING?2:1;
            return !store.futurStoreClientIdQueue.Contains(Pickup) && !store.futurStoreClientDayQueue.Contains(countdown);
        }
        private static void Sign(bool remote,int due,bool refuse,StoreClient? expected,int day,HashSet<int> omit,int quotedRate)
        {
            if(!HandKit.ArtisanOpen || day!=Day || !Available(Recover()) || due<Day || due>Day+1)return;
            var g=Guest;
            if(remote?(Day%3!=1 || due!=Day+1 || WorkshopVisitors.PresentCollector(g)):
                !ReferenceEquals(g,expected) || !WorkshopVisitors.PresentCollector(g))return;
            if(!remote && DailyVisit.UsingCollector || due>Day && !FreeTomorrow())return;
            var wallet=g;
            if(remote){wallet=new StoreClient{clientFaction="FACTION_LOWER_LEVEL",spriteName=SpriteDict.GetRandomScavSpriteName()};wallet.SetBudget(100);}
            int funds=wallet!.GetBudget();
            if(funds<4)return;
            var o=new CrewOrder{FeeRate=quotedRate,Signed=Day,Due=due,Remote=remote,Portrait=wallet.spriteName,Wallet=funds-4,Escrow=4,Sapphire=Sapphire(due),
                Bonus=PreferenceBonus(due),Arrived=due==Day?Day:-1,Supplied="bare"};
            if(due>Day)PlayerStore.Instance.QueueFuturClient(Pickup,1);
            o.SetAside=string.Join(",",omit.OrderBy(id=>id));
            Data.Remove(DraftKey);
            Data.Remove(DepositNote);
            Data.Remove("cs_skin:crew_bare_basis");
            if(!remote)Funds(g,due==Day?o.Wallet:0);
            if(refuse)Release(o,g);
            Save(o);Open();
        }
        private static void Prepare(CrewOrder o)
        {
            if(o.Prepared || o.Declined || o.Closed || o.Due<Day || PlayerStore.Instance.playerCash<4 ||
                !HandKit.CrewBookBench())return;
            PlayerStore.Instance.playerCash-=4;o.Prepared=true;o.Cost=4;o.Supplied="harbor_teal";Save(o);
        }
        private static (int gross,int fee) Quote(CrewOrder o,GameItem[] lot,bool supplied)
        {
            return o.Quote(lot.Length,lot.Sum(i=>Math.Min(o.Unit,Price(i,true))),supplied,
                (!supplied || !o.Sapphire) && lot.All(i=>Match(o,i)),0);
        }
        private static void Sell(string version,GameItem[] lot,bool supplied,int gross,int fee,StoreClient? expected)
        {
            var o=Recover();var g=Guest;
            bool Valid()=>o!=null && !o.Closed && o.Arrived==Day && Here(o,g) && g==expected && Guest==g &&
                (!supplied || o.Prepared) && !o.Declined && lot.All(i=>Eligible(i) && Coated(i)) &&
                Quote(o,lot,supplied)==(gross,fee) && gross>0 && gross<=g!.GetBudget()+o.Escrow &&
                (long)PlayerStore.Instance.playerCash+gross-fee<=int.MaxValue;
            if(o==null || o.Encode()!=version || !Valid())return;
            o.LeftBefore=g!.GetBudget()+o.Escrow;o.Gross=gross;o.Fee=fee;o.Count=lot.Length+(supplied?1:0);
            Data["cs_skin:crew_bare_basis"]=lot.Sum(i=>Price(i,true)).ToString(System.Globalization.CultureInfo.InvariantCulture);
            o.Pieces=string.Join(",",lot.Select(i=>i.uniqueId));Save(o);
            if(lot.Length>0)
            {
                string pending=o.Encode();
                WorkshopPickup.TransferLot(WorkshopInventory.Main,lot,Data,o.Proof,
                    ()=>Current?.Encode()==pending && Valid());
                if(!WorkshopReceipts.Delivered(Data,o.Proof)){if(Current?.Encode()!=pending)return;o.Gross=0;o.Fee=0;o.Count=0;o.Pieces="";Save(o);return;}
            }
            Finish(o,g);
        }
        private static string Material(CrewOrder o)=>L(o.Prepared?"coated_cutter":"bare");
        private const string DraftKey="cs_skin:crew_set_aside_draft";
        // Both signing choices use the same pricing and set-aside rules as physical handover.
        private static (int count,int gross,int fee) ShelfOffer(int due,GameItem[] stock,HashSet<int> omit,int wallet,int rate)
        {
            var o=new CrewOrder{FeeRate=rate,Sapphire=Sapphire(due),Bonus=PreferenceBonus(due)};
            var lot=stock.Where(i=>!omit.Contains(i.uniqueId) && Coated(i)).OrderByDescending(i=>Match(o,i)).Take(2).ToArray();
            for(int count=lot.Length;count>0;count--)
            {
                var bid=Quote(o,lot.Take(count).ToArray(),false);
                if(bid.gross<=wallet)return(count,bid.gross,bid.fee);
            }
            return (0,0,0);
        }
        internal static void Open()=>Draw(true);
        internal static void Refresh()=>Draw(false);
        private static void Draw(bool recover)
        {
            if(!HandKit.ArtisanOpen)return;
            var b=HandKit.CrewSheet();
            var o=recover?Recover():Current;var g=Guest;int day=Day;
            var stock=o?.Declined==true && !o.Closed?Array.Empty<GameItem>():Stock();
            string draftPrefix=day+"|";
            bool signed=o!=null && !o.Closed;
            bool faceTerms=Available(o) && WorkshopVisitors.PresentCollector(g) && !DailyVisit.UsingCollector;
            string excluded=signed?o!.SetAside:Data.TryGetValue(DraftKey,out var draft) && draft.StartsWith(draftPrefix,StringComparison.Ordinal)?draft.Substring(draftPrefix.Length):"";
            var omit=new HashSet<int>(excluded.Split(new[]{','},StringSplitOptions.RemoveEmptyEntries).Select(int.Parse));
            b.AddLabel(MarketPanel.L("desk_date",day),"day")
                .AddLabel(MarketPanel.L(faceTerms?"desk_request":o!=null && o.Closed?"desk_receipted":signed?(o!.Declined?"desk_substitution":"desk_for_pickup"):"desk_request"),"heading")
                .AddLabel(signed && o!.Declined?L("native_counter"):MarketPanel.L("desk_units",2),"quantity");
            int? funds=faceTerms?g!.GetBudget():signed?o!.Wallet+o.Escrow:null;
            b.AddLabel(!faceTerms && o?.Closed==true?L("buyer_left",o.Wallet):funds.HasValue?MarketPanel.L("desk_budget",funds.Value):MarketPanel.L("desk_no_buyer"),"balance");
            if(faceTerms)
            {
                void Term(int due,string key)
                {
                    int wallet=g!.GetBudget(),rate=HandKit.NetworkRate;
                    bool sapphire=Sapphire(due);
                    var bid=ShelfOffer(due,stock,omit,wallet,rate);
                    var clientQuote=new CrewOrder{FeeRate=rate}.Quote(0,0,true,false,0);
                    string amount=bid.count>0?L("lot_estimate",bid.count,bid.gross,bid.gross-bid.fee):
                        wallet>=clientQuote.gross?L("client_estimate",clientQuote.gross,clientQuote.gross-clientQuote.fee):L("no_ready_lot");
                    b.AddButton(L(key,due)+"\n"+amount,()=>{
                        if(!HandKit.CurrentCrewSheet(b) || !WorkshopVisitors.PresentCollector(g) || Guest!=g)return;
                        if(Day!=day || g.GetBudget()!=wallet || HandKit.NetworkRate!=rate || Sapphire(due)!=sapphire ||
                            ShelfOffer(due,Stock(),omit,wallet,rate)!=bid){Open();return;}
                        Sign(false,due,false,g,day,omit,rate);
                    },key);
                    b.Last.SetInteractable(wallet>=4 && (due==day || FreeTomorrow()));
                }
                Term(day,"now");Term(day+1,"later");
            }
            b.BeginScroll(240);
            if(o!=null && o.Closed)
            {
                // Early briefs recorded a completed substitute sale in Gross on a declined job.
                int orderPaid=o.Declined?0:o.Gross;
                b.AddLabel(L("receipt",orderPaid,o.Fee,orderPaid-o.Fee,o.Cost));
                b.AddLabel(L("settled_days",o.Signed,o.Due));
                if(faceTerms)b.AddLabel(L("buyer_left",o.Wallet));
                if(o.Arrived>=0 && o.Arrived!=o.Due)b.AddLabel(L("attended",o.Arrived));
            }
            if(o!=null && (o.Closed || o.Declined))
            {
                ShowDeposit(b,o);
                b.AddLabel(o.Prepared?L("returned_used",Material(o)):L("returned",Material(o),4));
            }
            long counterPaid=(o?.NativePaid??0)+(o?.Closed==true && o.Declined?(long)o.Gross:0);
            if(counterPaid>0)b.AddLabel(L("native_receipt",counterPaid));
            if(Available(o))
            {
                int firstDue=WorkshopVisitors.PresentCollector(g)?day:day+1;
                var preview=new CrewOrder{FeeRate=HandKit.NetworkRate,Sapphire=Sapphire(firstDue),Bonus=PreferenceBonus(firstDue)};
                b.AddLabel(L("brief",preview.Unit,preview.Service,preview.Bonus,L(preview.Sapphire?"sapphire":"cool")));
                b.AddLabel(L("terms",preview.FeeRate));
                var offers=stock.Where(i=>!omit.Contains(i.uniqueId)).ToArray();
                var finished=offers.Where(Coated).OrderByDescending(i=>Match(preview,i)).Take(2).ToArray();
                foreach(int count in Enumerable.Range(1,finished.Length))
                {
                    var group=finished.Take(count).ToArray();
                    var bid=Quote(preview,group,false);
                    b.AddLabel(L("quote",L(count==2?"full":"partial",string.Join(", ",group.Select(i=>"#"+i.uniqueId))),bid.gross,bid.fee,bid.gross-bid.fee));
                }
                if(WorkshopVisitors.PresentCollector(g))b.AddLabel(CounterPreference.Terms(CounterPreference.Tools,g!));
                if(!FreeTomorrow())b.AddLabel(L("slot_full"));
                if(WorkshopVisitors.PresentCollector(g) && !DailyVisit.UsingCollector)
                {
                    b.AddLabel(L("available",g!.GetBudget()));

                    if(FreeTomorrow())b.AddLabel(L("tomorrow_terms",PreferenceBonus(day+1),L(Sapphire(day+1)?"sapphire":"cool")));
                    b.AddButton(L("refuse"),()=>Sign(false,day,true,g,day,omit,preview.FeeRate));
                }
                else if(!WorkshopVisitors.PresentCollector(g) && day%3==1 && FreeTomorrow())b.AddButton(L("letter",day+1),()=>Sign(true,day+1,false,null,day,omit,preview.FeeRate));
                else b.AddLabel(L("waiting"));
            }
            else if(o!=null && !o.Closed)
            {
                string version=o.Encode();
                b.AddLabel(L("signed",o.Signed,o.Due,o.Wallet,o.Escrow,Material(o),o.Cost))
                    .AddLabel(L("brief",o.Unit,o.Service,o.Bonus,L(o.Sapphire?"sapphire":"cool")));
                if(!o.Prepared && !o.Declined && day<=o.Due && (!o.Remote || Here(o,g)))b.AddButton(L("prepare"),()=>{
                    if(Current?.Encode()==version && Day==day)Prepare(o);Open();
                });
                bool present=Here(o,g);
                void Option(GameItem[] lot,bool supplied)
                {
                    var q=Quote(o,lot,supplied);
                    string ids=string.Join(", ",lot.Select(i=>"#"+i.uniqueId));
                    if(supplied)ids+=" + "+L("client_piece");
                    b.AddLabel(L("quote",L(lot.Length+(supplied?1:0)==2?"full":"partial",ids),q.gross,q.fee,q.gross-q.fee));
                    b.AddLabel(HandKit.FeeLine(q.gross,Math.Max(0,q.gross-lot.Sum(i=>Math.Min(o.Unit,Price(i,true)))),o.FeeRate,o.Cost+lot.Sum(i=>Price(i,true))));
                    if(present && q.gross>0 && q.gross<=o.Wallet+o.Escrow && !o.Declined)
                        b.AddButton(L("deliver",ids),()=>{Sell(version,lot,supplied,q.gross,q.fee,g);Open();});
                }
                var chosen=stock.Where(i=>!omit.Contains(i.uniqueId)).ToArray();
                var good=chosen.Where(Coated).OrderByDescending(i=>Match(o,i)).ToArray();
                if(!o.Declined)
                {
                    if(good.Length>=2)Option(good.Take(2).ToArray(),false);
                    if(good.Length>=1){if(o.Prepared)Option(good.Take(1).ToArray(),true);Option(good.Take(1).ToArray(),false);}
                    if(o.Prepared)Option(Array.Empty<GameItem>(),true);
                    if(present)b.AddButton(L("fallback"),()=>{if(Current?.Encode()==version && Here(o,Guest)){Release(o,g);Save(o);}Open();});
                }
                else
                {
                    if(present)b.AddLabel(CounterPreference.Terms(CounterPreference.Tools,g!));
                    b.End().AddButton(MarketPanel.L("slip_trade"),b.Handle.Close,"pick").AddButton(L("other"),HandKit.OpenOtherOrders,"back");
                    HandKit.FinishCrewSheet(b,false);return;
                }
            }
            b.AddLabel(MarketPanel.L("desk_stock",stock.Length),"stock_section");
            foreach(var i in stock)
            {
                int id=i.uniqueId;
                b.AddButton(L(omit.Contains(id)?"include":"exclude",i.name,id,Price(i,false)),()=>{
                    if(!HandKit.CurrentCrewSheet(b))return;
                    if(Day!=day || Current?.Encode()!=o?.Encode()) {Open();return;}
                    if(!omit.Add(id))omit.Remove(id);
                    string ids=string.Join(",",omit.OrderBy(value=>value));
                    if(signed){o!.SetAside=ids;Save(o);}else Data[DraftKey]=draftPrefix+ids;
                    Open();
                });
            }
            if(stock.Length==0)b.AddLabel(L("empty"));
            b.End().AddButton(MarketPanel.L("desk_pick"),()=>HandKit.ScrollStock(b),"pick").AddButton(L("other"),HandKit.OpenOtherOrders,"back");
            HandKit.FinishCrewSheet(b,faceTerms);
        }
    }
    internal static partial class HandKit
    {
        internal static CustomUIBuilder CrewCard()=>Card();
        internal static bool CrewBookBench()
        {
            if(WorkshopTicket.HoldsDailyBench(tickets) || !HandKitStock.Read(tickets.Tin,out var stock) ||
                !stock.TryReserve(tickets.Day,1,0,out var booked))return false;
            tickets.Tin=booked;return true;
        }
        internal static bool CrewHeld(GameItem i)
        {
            if(DisplayHold(i,false))return true;
            var t=tickets.Record==""?null:WorkshopTicket.Read(tickets.Record);
            var pair=StationPair.Current(tickets.Data);
            return t!=null && !t.Finished && t.ItemId==i.uniqueId ||
                pair?.Step==PairStep.Booked && (pair.Cutter==i.uniqueId || pair.Knife==i.uniqueId);
        }
    }
}
