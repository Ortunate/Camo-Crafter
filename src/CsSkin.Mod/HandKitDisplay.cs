using System;
using System.Collections.Generic;
using CsSkin.Core;
using HarmonyLib;

namespace CsSkin.Mod
{
    internal static partial class HandKit
    {
        private static int AsIs(GameItem? item)
        {
            if(item==null) return 0;
            long value=item.GetCurrentValue(false,false,true,false,0);
            return (int)Math.Max(0,Math.Min(int.MaxValue,value));
        }
        private static GameItem? inspecting;
        private static string? lastWindow;
        private static ShopWindow? parsedWindow;
        private static string? lastSeries;
        private static StationSeries? parsedSeries;
        internal static bool DisplayHold(GameItem item,bool allowInspection)
        {
            if(!HeatRuntime.Ready || !PlayerStore.HasInstance || item==null || allowInspection && ReferenceEquals(inspecting,item)) return false;
            var data=tickets.Data;
            if(data.TryGetValue(StationSeries.Key,out string series))
            {
                if(series!=lastSeries){parsedSeries=StationSeries.Current(data);lastSeries=series;}
                if(parsedSeries?.Holds(item.uniqueId)==true) return true;
            }
            if(!data.TryGetValue(ShopWindow.StockKey,out string raw))return false;
            if(raw!=lastWindow){parsedWindow=ShopWindow.Current(tickets.Data);lastWindow=raw;}
            return parsedWindow?.Holds==true && parsedWindow.Id==item.uniqueId;
        }
        private static GameItem? HeldItem(int id,string sprite)
        {
            var items=WorkshopInventory.Main?.childItems;
            if(items==null) return null;
            foreach(var item in items) if(item!=null && item.uniqueId==id)
            {
                var old=inspecting;
                inspecting=item;
                try{return TicketCounter.Find(id,sprite);}
                finally{inspecting=old;}
            }
            return null;
        }
        private static bool Wants(StoreClient? buyer,GameItem? item)=>buyer!=null && item!=null &&
            (buyer.clientIntent==StoreClient.ClientIntent.BUY || buyer.clientIntent==StoreClient.ClientIntent.SELLNBUY) &&
            buyer.IsClientBuyingThisItem(item);
        private static void ResumeDisplay(bool visit)
        {
            var w=ShopWindow.Current(tickets.Data);
            if(w==null || !w.Holds) return;
            var store=PlayerStore.Instance;
            var buyer=visit?store.currentClientInstance?.GetClientBlueprint():null;
            var item=visit?HeldItem(w.Id,w.Sprite):null;
            int pickupDay=tickets.Day;
            w.Resume(tickets,ref store.playerCash,Wants(buyer,item),(key,id,sprite,tag)=>{
                var targetItem=HeldItem(id,sprite);
                if(targetItem==null || ModEntry.Raw(targetItem)!=tag) return;
                WorkshopPickup.Transfer(WorkshopInventory.Main,targetItem,tickets.Data,key,null,()=>
                    HeldItem(id,sprite)==targetItem && ModEntry.Raw(targetItem)==tag && ShopWindow.Current(tickets.Data)?.Encode()==w.Encode() &&
                    tickets.Open && tickets.Day==pickupDay && (long)store.playerCash+w.Price<=int.MaxValue);
            });
        }
        internal static void WindowVisit()
        {
            if(!HeatRuntime.Ready || !PlayerStore.HasInstance || recovering) return;
            if(PlayerStore.Instance.currentClientInstance?.GetClientBlueprint()?.identifier==DailyVisit.Pickup)RecoverTicket();
            recovering=true;
            try{ResumeDisplay(true);}
            catch(Exception ex){ModEntry.Warning("Window collection: "+ex.Message);}
            finally{recovering=false;}
        }
        private static IEnumerable<GameItem> FinishedStock()
        {
            var items=WorkshopInventory.Main?.childItems;
            if(items==null) yield break;
            var pair=StationPair.Current(tickets.Data);
            var order=tickets.Record==""?null:WorkshopTicket.Read(tickets.Record);
            foreach(var i in items)
            {
                if(i==null || PaintDealer.Maximum(i.spritePath)==0 || SkinCatalog.Find(ModEntry.State(i)?.SkinId??"")==null) continue;
                int id=i.GetUniqueID();
                if(order!=null && !order.Finished && order.ItemId==id || pair?.Step==PairStep.Booked && (id==pair.Cutter || id==pair.Knife)) continue;
                if(TicketCounter.Find(id,i.spritePath)==i) yield return i;
            }
        }
        private static void PinButton(CustomUIBuilder b,string card)
        {
            if(ArtisanOpen && tickets.Morning && !ShopWindow.PinnedThisCycle(tickets.Data,tickets.Day) &&
                ShopWindow.Current(tickets.Data)?.Blocks(tickets.Day)!=true)
                b.AddLabel(L("window_pin_terms"),"pinterms").AddButton(L("window_pin",RegistrationJig.CycleEnd(tickets.Day)+1),()=>{
                    if(ArtisanOpen) ShopWindow.Pin(tickets,card);
                    DisplayCard();
                },"pin");
        }
        private static void DisplayCard()
        {
            RecoverTicket();
            var w=ShopWindow.Current(tickets.Data);
            if(!ArtisanOpen && w==null){OpenBookPage();return;}
            var b=BeginBusiness(19,"window_title",w==null?L("sheet_display"):L("window_piece",w.Id),w==null?L("desk_date",tickets.Day):L("window_step_"+(int)w.Step),w?.Sprite??"work_order_folder",w==null?null:ItemSkinState.Decode(w.Tag));
            if(w!=null)
            {
                if(w.Step==WindowStep.Paid)b.AddLabel(FeeLine(w.Price,Math.Max(0,w.Price-w.BareBasis),w.NetworkRate,w.Estimate));
                b.AddLabel(L("window_receipt",w.Id,L("window_step_"+(int)w.Step),w.Price,w.Step==WindowStep.Paid?w.Budget-w.Price:w.Budget));
                if(w.Holds)
                {
                    AddSampleImage(b,w.Sprite,ItemSkinState.Decode(w.Tag)!,L("window_piece",w.Id),2);
                    b.AddLabel(L("window_terms",w.Estimate,w.Floor,w.Budget,w.Day+1))
                        .AddButton(L("window_withdraw"),()=>{w.Withdraw(tickets);DisplayCard();});
                }
            }
            if(!ArtisanOpen){b.AddButton(L("close"),b.Handle.Close,"workshop_close").ShowBusiness(19);return;}
            string? pinned=ShopWindow.OnDisplay(tickets.Data,tickets.Day);
            if(pinned!=null)
            {
                if(pinned.Contains("/")) PairImages(b,StationPair.Read(pinned));
                else
                {
                    var card=WorkshopSample.Read(pinned);
                    AddSampleImage(b,card.Sprite,card.State,L("sample_reference",card.Day),2);
                }
                b.AddLabel(L("window_pinned",RegistrationJig.CycleEnd(tickets.Day)+1));
                if(ShopWindow.CanUnpin(tickets)) b.AddButton(L("window_undo"),()=>{ShopWindow.Unpin(tickets);DisplayCard();});
            }
            else if(w?.Blocks(tickets.Day)!=true)
            {
                b.AddLabel(L("window_choice")).AddButton(L("sample_book"),()=>OpenSampleBook());
                int count=0;
                foreach(var item in FinishedStock())
                {
                    var offer=ShopWindow.Quote(tickets,item.uniqueId,item.spritePath,AsIs(item),NetworkRate);
                    if(offer==null) continue;
                    count++; b.AddButton(item.name+" #"+item.uniqueId,()=>WindowOffer(offer));
                }
                if(count==0) b.AddLabel(L("window_empty"));
            }
            else if(!w.Holds) b.AddLabel(L("window_free",RegistrationJig.CycleEnd(w.Day)+1));
            b.AddButton(L("kit_title"),Open).AddButton(L("close"),b.Handle.Close,"workshop_close").ShowBusiness(19);
        }
        private static void WindowOffer(ShopWindow w)
        {
            var b=BeginBusiness(20,"sheet_broker",L("window_piece",w.Id),L("sheet_bid_floor",w.Floor,w.Budget,w.Day+1),w.Sprite,ItemSkinState.Decode(w.Tag));
            bool visible=AddSampleImage(b,w.Sprite,ItemSkinState.Decode(w.Tag)!,L("skin_"+ItemSkinState.Decode(w.Tag)!.SkinId),2);
            b.AddLabel(L("window_terms",w.Estimate,w.Floor,w.Budget,w.Day+1)).AddLabel(L("window_broker"));
            foreach(int price in new[]{w.Floor,w.Budget})b.AddLabel(FeeLine(price,Math.Max(0,price-w.BareBasis),w.NetworkRate,w.Estimate));
            var queue=PlayerStore.Instance.storeClientManager?.clientStack;
            if(queue!=null)
            {
                var item=TicketCounter.Find(w.Id,w.Sprite);
                int interested=0;
                foreach(var visitor in queue) if(Wants(visitor,item)) interested++;
                b.AddLabel(L("window_queue",interested,queue.Count));
            }
            void place(bool immediate)
            {
                if(visible && ArtisanOpen) w.Place(tickets,AsIs(TicketCounter.Find(w.Id,w.Sprite)),immediate);
                b.Handle.Close();DisplayCard();
            }
            b.AddButton(L(tickets.Morning?"window_reserve_floor":"window_now",w.Floor),()=>place(true));
            if(tickets.Morning) b.AddButton(L("window_wait"),()=>place(false));
            b.AddButton(L("kit_cancel"),()=>{b.Handle.Close();DisplayCard();},"back").ShowBusiness(20);
        }
    }

    [HarmonyPatch(typeof(PlayerStore),nameof(PlayerStore.GetNextClient))]
    internal static class WindowArrival
    {
        static void Prefix(PlayerStore __instance,out StoreClientInstance __state)=>__state=__instance.currentClientInstance;
        static void Postfix(PlayerStore __instance,StoreClientInstance __state)
        { if(__instance.currentClientInstance!=null && !ReferenceEquals(__state,__instance.currentClientInstance)) HandKit.WindowVisit(); }
    }
    [HarmonyPatch(typeof(GameItem),nameof(GameItem.MayRemove))]
    internal static class DisplayMovement
    {
        static void Postfix(GameItem __instance,ref bool __result)
        { if(__result && HandKit.DisplayHold(__instance,true)) __result=false; }
    }
    [HarmonyPatch(typeof(GameGridInventory),nameof(GameGridInventory.Expel))]
    internal static class DisplayCustody
    {
        static bool Prefix(GameGridInventory __instance,GameItem __0)=>
            !HandKit.DisplayHold(__0,false) || WorkshopPickup.Entering(__instance,__0);
    }
    [HarmonyPatch(typeof(PlayerStore),nameof(PlayerStore.CanSellThisItem))]
    internal static class DisplaySale
    {
        static void Postfix(GameItem __0,ref bool __result)
        { if(__result && HandKit.DisplayHold(__0,false)) __result=false; }
    }
}
