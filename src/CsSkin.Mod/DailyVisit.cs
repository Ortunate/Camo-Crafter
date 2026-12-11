using System;
using System.Collections.Generic;
using System.Globalization;
using CsSkin.Core;

namespace CsSkin.Mod
{
    // A collector can fund the older workshop briefs out of their actual counter wallet.
    internal sealed class DailyVisit : IOrderVisits
    {
        internal static readonly DailyVisit Instance=new DailyVisit();
        internal const string Pickup="cs_skin_daily_order_pickup";
        private const string Prefix="cs_skin:attended_order_";
        private static Dictionary<string,string> Data=>PlayerStore.Instance.ModData();
        private static int Day=>StoreStation.GetDayCounter();
        private static StoreClient? Guest=>PlayerStore.Instance.currentClientInstance?.GetClientBlueprint();
        private static int Get(string field,int fallback=-1)=>Data.TryGetValue(Prefix+field,out var text) &&
            int.TryParse(text,NumberStyles.Integer,CultureInfo.InvariantCulture,out var value)?value:fallback;
        private static void Set(string field,int value)=>Data[Prefix+field]=value.ToString(CultureInfo.InvariantCulture);
        private static bool Bound(string kind,int day)=>Get("signed")==day && Data.TryGetValue(Prefix+"kind",out var owner) && owner==kind;
        private static bool Active=>Data.TryGetValue(Prefix+"kind",out _) && Get("closed")==0;
        internal static bool HasActiveBooking=>Active;
        internal static bool UsingCollector=>Active && Get("signed")==Day;
        internal static void OrdinaryPurchase(StoreClient buyer,GameItem item,int paid)
        {
            if(!ReferenceEquals(buyer,Guest))return;
            if(UsingCollector && Get("due")==Day)Set("left",buyer.GetBudget());
            if(!OwnsAlternativeWallet(buyer))return;
            Set("left",buyer.GetBudget());
            Set("alternativePaid",Get("alternativePaid",0)+paid);
            Set("lastItem",item.uniqueId);
        }
        internal static void ShowReceipt(CustomUIBuilder b,string kind,int day)
        {
            if(!Bound(kind,day))return;
            b.AddLabel(MarketPanel.L("attended_receipt",day,Get("due"),Get("held"),Get("paid"),Get("left")));
            if(Guest!=null && IsAlternativeVisit(Guest))b.AddLabel(CounterPreference.Terms(Category,Guest));
            if(Get("alternativePaid",0)>0)b.AddLabel(MarketPanel.L("attended_purchase",Get("lastItem"),Get("alternativePaid"),Get("left")));
        }
        private static bool OwnsAlternativeWallet(StoreClient buyer)
        {
            if(Get("alternativeDay")!=Day || !ReferenceEquals(buyer,Guest))return false;
            return Day==Get("signed")?buyer.identifier==WorkshopVisitors.Collector:
                buyer.identifier==Pickup && Get("arrived")==Day && Get("dismissed")!=Day;
        }
        private static bool IsAlternativeVisit(StoreClient buyer)=>OwnsAlternativeWallet(buyer) && !buyer.isBusinessComplete &&
            (buyer.identifier==Pickup || WorkshopVisitors.PresentCollector(buyer));
        internal static string Category=>Data.TryGetValue(Prefix+"category",out var saved)?saved:
            Data.TryGetValue(Prefix+"kind",out var kind) && kind=="daily" && HandKit.IsPaletteOrder(Get("signed"))
                ?CounterPreference.Firearm:CounterPreference.Melee;
        internal static bool HasRefundToday=>Get("alternativeDay")==Day;
        internal static bool AtAlternative(StoreClient buyer)=>IsAlternativeVisit(buyer);
        internal static bool AcceptsAlternative(StoreClient buyer,GameItem item)=>IsAlternativeVisit(buyer) &&
            CounterPreference.Accepts(buyer,item,Category);
        internal static bool CanOffer(int signed,int due,int price)=>Day==signed && WorkshopVisitors.PresentCollector(Guest) &&
            !CrewDesk.OwnsCounterWallet && Guest!.GetBudget()>=price && (due==Day || due==Day+1 && CrewDesk.FreeTomorrow());
        internal static void Describe(CustomUIBuilder card,int signed,int due,int price)
        {
            int left=WorkshopVisitors.PresentCollector(Guest)?Guest!.GetBudget():0;
            card.AddLabel(MarketPanel.L(CanOffer(signed,due,price)?"attended_offer":"attended_wait",signed,due,left));
        }
        internal static void DescribeStart(CustomUIBuilder card,WorkshopTicket t,bool clip,int passes)
        {
            if(Bound("daily",t.StartDay))Describe(card,t.StartDay,t.StartDay+passes-1,t.QuoteGross(clip,passes));
        }
        public bool Sign(string kind,int day,int due,int price,bool reserveNow)
        {
            if(Active || !CanOffer(day,due,price))return false;
            Data.Remove(Prefix+"category");Data[Prefix+"kind"]=kind;Data[Prefix+"portrait"]=Guest!.spriteName;
            Set("paper",0);Set("handed",0);Set("signed",day);Set("due",due);Set("held",0);Set("closed",0);
            Set("arrived",-1);Set("left",Guest.GetBudget());Set("paid",0);
            Set("alternativeDay",-1);Set("alternativePaid",0);Set("dismissed",-1);
            if(reserveNow)Hold(due,price);
            return true;
        }
        internal bool CanReserve(string kind,int day,int due,int price)=>!Bound(kind,day) ||
            Active && Get("held")==0 && CanOffer(day,due,price);
        public bool Reserve(string kind,int day,int due,int price)
        {
            if(!Bound(kind,day))return true; // Existing signatures retain their original pledged wallet.
            if(!CanReserve(kind,day,due,price))return false;
            Hold(due,price);
            return true;
        }
        private static void Hold(int due,int price)
        {
            var g=Guest!;
            Set("left",g.GetBudget()-price);Set("held",price);Set("due",due);
            if(due>Day)PlayerStore.Instance.QueueFuturClient(Pickup,1);
            g.SetClientBudget(due==Day?Get("left"):0);
            WorkshopVisitors.SyncCollector(g);
        }
        internal static bool OnSlip(int day)=>Bound("daily",day) && Get("paper")==1;
        internal static bool Stripe=>Get("stripe",1)==1;
        internal static void MarkSlip(bool stripe){Set("paper",1);Set("stripe",stripe?1:0);}
        internal static void AllowHandover()=>Set("handed",1);
        public bool AtPickup(string kind,int day)
        {
            if(!Bound(kind,day))return true;
            if(OnSlip(day) && Get("handed")!=1)return false;
            if(!Active || Get("held")<=0 || Day!=Get("due"))return false;
            return day==Day?WorkshopVisitors.PresentCollector(Guest):
                Get("arrived")==Day && Guest?.identifier==Pickup && !Guest.isBusinessComplete;
        }
        public void Close(string kind,int day,bool paid)
        {
            if(!Bound(kind,day))return;
            if(!Active)
            {
                RestoreOldWithdrawal();
                return;
            }
            if(!paid)Data[Prefix+"category"]=Category;
            int held=Get("held");
            bool current=day==Day && WorkshopVisitors.PresentCollector(Guest);
            int left=current && Get("due")==day?Guest!.GetBudget():Get("left");
            if(!paid)left+=held;
            Set("paid",paid?held:0);Set("left",left);Set("held",0);Set("closed",1);
            Set("alternativeDay",!paid && (Day==day || Day==Get("due"))?Day:-1);
            if(!paid && day==Day && Get("due")>Day)ReleaseAppointment();
            if(day==Day && held!=0)
            {
                WorkshopVisitors.SetCollectorLeft(day,left);
                if(current)Guest!.SetClientBudget(left);
            }
            else if(Guest?.identifier==Pickup && Get("arrived")==Day)Guest.SetClientBudget(left);
            if(!paid && Guest!=null && IsAlternativeVisit(Guest))Guest.mainDialogue.SetText(Guest.displayName,CounterPreference.Terms(Category,Guest));
        }
        private static void ReleaseAppointment()
        {
            var store=PlayerStore.Instance;
            int index=store.futurStoreClientIdQueue.IndexOf(Pickup);
            if(index<0 || index>=store.futurStoreClientDayQueue.Count)return;
            store.futurStoreClientIdQueue.RemoveAt(index);
            store.futurStoreClientDayQueue.RemoveAt(index);
        }
        internal static void RestoreOldWithdrawal()
        {
            // R2 kept a same-day refund in tomorrow's dedicated wallet until pickup.
            if(!PlayerStore.HasInstance || !HeatRuntime.Ready || Get("closed")!=1 || Get("paid")!=0 ||
                Data.ContainsKey(Prefix+"alternativeDay"))return;
            int signed=Get("signed"),due=Get("due");
            Set("alternativeDay",Day==signed || Day==due?Day:-1);
            if(signed!=Day || due<=Day || !PlayerStore.Instance.futurStoreClientIdQueue.Contains(Pickup))return;
            ReleaseAppointment();
            int left=Get("left");
            WorkshopVisitors.SetCollectorLeft(signed,left);
            if(WorkshopVisitors.PresentCollector(Guest))Guest!.SetClientBudget(left);
        }
        internal static StoreClient CreatePickup()
        {
            RestoreOldWithdrawal();
            var g=new StoreClient{identifier=Pickup,displayName=MarketPanel.L("visits_collector"),
                clientFaction="FACTION_LOWER_LEVEL",spriteName=Data.TryGetValue(Prefix+"portrait",out var portrait)?portrait:SpriteDict.GetRandomScavSpriteName(),
                clientIntent=StoreClient.ClientIntent.BUY,CanReturn=false,CanReturnAsBuyer=false,noAcceptingContraband=true};
            ModHelper.SetClientSource(g,ModEntry.Id);
            bool returning=Get("due")==Day && Get("signed")<Day && Get("dismissed")!=Day &&
                (Active || Get("alternativeDay")==Day || Get("arrived")==Day);
            g.SetClientBudget(returning?Math.Max(0,Get("left")):0);
            g.willAcceptItem=item=>AcceptsAlternative(g,item);
            g.mainDialogue.SetText(g.displayName,MarketPanel.L("attended_pickup"));
            int signed=Get("signed");
            g.OnArrival+=()=>{
                if(!returning || signed!=Get("signed") || Day!=Get("due") || Get("dismissed")==Day)return;
                g.SetClientBudget(Get("left"));
                Set("arrived",Day);
                HandKit.RecoverTicket();
                if(IsAlternativeVisit(g))g.mainDialogue.SetText(g.displayName,CounterPreference.Terms(Category,g));
            };
            g.onItemBought+=(item,amount)=>OrdinaryPurchase(g,item,amount);
            g.OnDismiss+=()=>{if(ReferenceEquals(Guest,g) && Get("arrived")==Day)Set("dismissed",Day);};
            g.AddBasicDialog();g.CompleteClientCreation(false);return g;
        }
    }
    internal static partial class HandKit
    {
        internal static bool IsPaletteOrder(int day)
        {
            if(tickets.Record.Length==0)return false;
            var order=WorkshopTicket.Read(tickets.Record);
            return order.StartDay==day && order.PaletteOrder;
        }
    }
}
