using System;
using System.Globalization;
using System.Linq;
using CsSkin.Core;
using HarmonyLib;

namespace CsSkin.Mod
{
    [HarmonyPatch(typeof(StoreClientListSupplier),nameof(StoreClientListSupplier.CreateHypertechSmuggler))]
    internal static class SmugglerCoatingTray
    {
        internal static void Postfix(StoreClient __result)
        {
            var stockPage=__result.mainDialogue.nextDialogue;
            if(stockPage?.endAction==null)return;
            stockPage.endAction+=()=>OpenFor(__result);
        }

        private static void OpenFor(StoreClient seller)
        {
            if(seller!=LoopMixer.Guest || !LoopMixer.AvailableToSell)return;
            LoopMixer.Put("offerDay",StoreStation.GetDayCounter());
            HandKit.MixerTray();
        }
    }

    internal static class LoopMixer
    {
        internal const string Id="cs_skin_closed_loop_mixer",Sprite="closed_loop_mixer",Smuggler="hypertech_smuggler";
        internal const int Price=72,Feed=2*EnamelBatch.PairCost,Binder=1,Power=1,RunCost=Feed+Binder+Power;
        private const string Prefix="cs_skin:loop_mixer/";
        internal static int Get(string key,int fallback=0)=>PlayerStore.Instance.ModData().TryGetValue(Prefix+key,out var s) &&
            int.TryParse(s,NumberStyles.None,CultureInfo.InvariantCulture,out var value)?value:fallback;
        internal static void Put(string key,int value)=>PlayerStore.Instance.ModData()[Prefix+key]=value.ToString(CultureInfo.InvariantCulture);
        internal static StoreClient? Guest
        {
            get
            {
                if(!PlayerStore.HasInstance || !HandKit.ArtisanOpen || PlayerStore.Instance.storeState!=PlayerStore.StoreState.OPEN)return null;
                var g=PlayerStore.Instance.currentClientInstance?.GetClientBlueprint();
                return g!=null && g.identifier==Smuggler && !g.isBusinessComplete?g:null;
            }
        }
        internal static bool AvailableToSell=>Get("installed")==0 && Get("soldDay",-1)!=StoreStation.GetDayCounter();
        internal static bool TrayOpen=>Guest!=null && AvailableToSell && Get("offerDay",-1)==StoreStation.GetDayCounter();
        internal static GameItem Create()
        {
            var item=ItemDirectory.CreateEmptyItem(Id).SetSpriteAndShapeFromMod(ModEntry.Id,Sprite);
            item.name=MarketPanel.L("mixer_name");item.shortDescription=MarketPanel.L("mixer_desc");
            item.unitValue=Price;item.SetGameItemType("TOOL");item.EnableTag("cs_skin_mixer_module",false);
            item.mayStackItemFunc=(a,b)=>false;
            item.mayActivateSlotItemFunc=(i,g,s)=>CanFit(i);
            item.canActivateSlotItemFunc=item.mayActivateSlotItemFunc;
            item.onActivateSlotItemFunc=(i,g,s)=>{if(CanFit(i))HandKit.MixerFitting(i);};
            return item;
        }
        internal static bool CanFit(GameItem item)
        {
            if(!PlayerStore.HasInstance || !HandKit.ArtisanOpen || Get("installed")!=0 || !WorkshopOrderBook.HasOwnedKit)return false;
            var floor=WorkshopInventory.Main;
            return floor!=null && item.identifier==Id && item.unitCount==1 && item.parentInventory==floor &&
                floor.childItems.Contains(item) && GeneralHelper.IsItemOwned(item) && !item.isDebugMenu &&
                item.MayRemove() && !Transactions.IsQuoted(item);
        }
        internal static bool Fit(GameItem item)
        {
            if(!CanFit(item) || !WorkshopInventory.Main.Expel(item))return false;
            Put("installed",1);item.Destroy();return true;
        }
        internal static bool Purchase(StoreClient guest,int day)
        {
            var store=PlayerStore.Instance;
            if(guest!=Guest || !TrayOpen || day!=StoreStation.GetDayCounter() || Get("soldDay",-1)==day ||
                store.playerCash<Price || Get("installed")!=0 || WorkshopInventory.Main==null)return false;
            var item=ModHelper.SpawnItem(Id);
            if(item==null || item.identifier!=Id)return false;
            ModHelper.SetItemOwnerShip(item,true);
            if(GraphUtils.TryAcceptAll(WorkshopInventory.Main,item,1)!=0)
            {
                if(item.parentInventory==null)item.Destroy();
                return false;
            }
            store.playerCash-=Price;Put("soldDay",day);Put("smugglerPaid",Price);return true;
        }
    }

    internal static partial class WorkshopVisitors
    {
        internal static void DeliverMixerFeed()
        {
            Set("pigmentPairs",Number("pigmentPairs")-2);
            Set("supplierCash",Number("supplierCash")+LoopMixer.Feed+LoopMixer.Power);
        }
    }

    internal static partial class HandKit
    {
        internal static void MixerTray()=>MixerTray("");
        private static void MixerTray(string message)
        {
            var guest=LoopMixer.Guest;
            if(guest==null || !LoopMixer.TrayOpen)return;
            int day=tickets.Day;
            var b=BeginBusiness(27,"mixer_tray",L("mixer_name"),L("mixer_offer",LoopMixer.Price,tickets.Cash),LoopMixer.Sprite);
            
            b.AddLabel(L("mixer_desc"));
            if(message!="")b.AddLabel(L(message));
            bool sold=LoopMixer.Get("soldDay",-1)==day;
            b.AddButton(L(sold?"mixer_sold":"mixer_buy"),()=>{
                if(BusinessWindow(27)!=b.Handle || !b.Handle.IsVisible || guest!=LoopMixer.Guest)return;
                if(LoopMixer.Purchase(guest,day))b.Handle.Close();
                else MixerTray("mixer_unavailable");
            });
            b.Last.SetInteractable(!sold && LoopMixer.Get("installed")==0 && tickets.Cash>=LoopMixer.Price);
            b.AddButton(L("close"),b.Handle.Close,"workshop_close").ShowBusiness(27);
        }
        internal static void MixerFitting(GameItem item)
        {
            var b=BeginBusiness(28,"sheet_fit",L("mixer_name"),L("mixer_fit"),LoopMixer.Sprite);
            b.AddLabel(L("mixer_desc"));
            b.AddButton(L("mixer_fit"),()=>{
                if(BusinessWindow(28)==b.Handle && b.Handle.IsVisible && LoopMixer.Fit(item)){b.Handle.Close();EnamelCard("mixer_reference_hint");}
            },"apply").AddButton(L("close"),b.Handle.Close,"workshop_close").ShowBusiness(28);
        }
        private static void AddMixerReference(CustomUIBuilder b,ShelfJar lot)
        {
            if(LoopMixer.Get("installed")==0 || lot.Marks!=PaintDealer.JarCapacity || LoopMixer.Get("pending")!=0)return;
            b.AddButton(L("mixer_save",lot.Serial),()=>{
                if(BusinessWindow(26)!=b.Handle || !b.Handle.IsVisible || !ArtisanOpen || LoopMixer.Get("pending")!=0 ||
                    !GeneralHelper.IsItemOwned(lot.Item) || !PlayerStore.Instance.FindAllItem(false).Contains(lot.Item) ||
                    ShelfJar.Read(lot.Item)?.Marks!=PaintDealer.JarCapacity)return;
                LoopMixer.Put("reference",lot.Serial);EnamelCard();
            });
        }
        private static StoreClient? examinedSupplier;
        internal static void CheckMixerDelivery()
        {
            if(!HeatRuntime.Ready || !PlayerStore.HasInstance){examinedSupplier=null;return;}
            var guest=PlayerStore.Instance.currentClientInstance?.GetClientBlueprint();
            if(guest==null || guest.identifier!=WorkshopVisitors.Artisan){examinedSupplier=null;return;}
            if(guest==examinedSupplier || guest!=WorkshopVisitors.CounterGuest)return;
            examinedSupplier=guest;
            if(LoopMixer.Get("pending")>0)RunMixer(guest);
        }
        private static bool RunMixer(StoreClient? guest)
        {
            int remaining=LoopMixer.Get("pending");
            if(remaining<1 || remaining>2 || LoopMixer.Get("reference")==0 || LoopMixer.Get("installed")==0 ||
                guest==null || WorkshopVisitors.PigmentPairs(guest)<2 || !CounterFree() || !WorkshopOrderBook.HasOwnedKit ||
                WorkshopTicket.HoldsDailyBench(tickets) || !HandKitStock.Read(tickets.Tin,out var tin) ||
                !tin.TryReserve(tickets.Day,1,0,out string booked))return false;
            var empty=ShelfJar.Available().FirstOrDefault(l=>l.Marks==0);
            int deposit=empty==null?PaintDealer.Deposit:0;
            if(tickets.Cash<LoopMixer.RunCost+deposit || WorkshopInventory.Main==null)return false;
            ref int cash=ref PlayerStore.Instance.playerCash;
            if(!ShelfJar.Fill(empty,ref cash,PaintDealer.JarCapacity,LoopMixer.RunCost))return false;
            WorkshopVisitors.DeliverMixerFeed();cash-=LoopMixer.RunCost;tickets.Tin=booked;
            LoopMixer.Put("pending",remaining-1);LoopMixer.Put("lastDay",tickets.Day);return true;
        }
        private static void AddMixerControls(CustomUIBuilder b,StoreClient? guest)
        {
            if(LoopMixer.Get("installed")==0)return;
            int reference=LoopMixer.Get("reference"),pending=LoopMixer.Get("pending");
            if(reference==0){b.AddLabel(L("mixer_reference_hint"));return;}
            b.AddLabel(L("mixer_terms",reference,LoopMixer.Feed,LoopMixer.Binder,LoopMixer.Power,PaintDealer.Deposit));
            int lastDay=LoopMixer.Get("lastDay");
            b.AddLabel(lastDay>0?L("mixer_status",pending,lastDay):L("mixer_not_started",pending));
            bool Live()=>businessPages[25].Builder==b && b.Handle.IsVisible && ArtisanOpen &&
                businessPages[25].Seen==DeskRevision() &&
                LoopMixer.Get("pending")==pending && LoopMixer.Get("reference")==reference;
            b.AddButton(L(pending==0?"mixer_queue":"mixer_cancel"),()=>{
                if(!Live())return;
                LoopMixer.Put("pending",pending==0?2:0);
                if(pending==0)RunMixer(guest);
                EnamelCard();
            });
            if(pending>0 && WorkshopVisitors.PigmentPairs(guest)==2)
                b.AddButton(L("mixer_retry"),()=>{
                    if(Live())EnamelCard(RunMixer(guest)?"":"mixer_wait");
                });
        }
    }
}
