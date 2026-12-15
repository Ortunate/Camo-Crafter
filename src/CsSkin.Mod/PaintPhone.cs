using System;
using System.Globalization;
using HarmonyLib;

namespace CsSkin.Mod
{
    internal static class PaintPhone
    {
        internal const long Number=8848;
        internal const string DialogId="cs_skin_paint_8848";
        private const string Dialed="paint_phone_dialed_v1", LastOrder="paint_phone_delivery_day_v1";
        private const int Price=12;
        private static readonly Func<StorePhoneClient,Dialogue> Answer=Call;
        private static StorePhoneClient? contact;
        private static Dialogue? quote;
        private static int callId;
        private static bool enabled,remembered,delivering;

        internal static bool Conflicting=>
            PlayerStore.HasInstance && PlayerStore.Instance.PhoneClientDict!=null &&
            PlayerStore.Instance.PhoneClientDict.TryGetValue(Number,out var client) && client?.dialogFuncId!=DialogId ||
            PhoneClientList.DialogFuncs.TryGetValue(DialogId,out var handler) && handler!=Answer;

        internal static void Enable()
        {
            if(enabled)return;
            enabled=true;
            ModHook.OnGameLoadedInit+=Reset;
            if(!PhoneClientList.DialogFuncs.ContainsKey(DialogId))PhoneClientList.DialogFuncs.Add(DialogId,Answer);
        }
        private static void Reset(){callId++;quote=null;contact=null;remembered=false;}
        internal static void Disable()
        {
            enabled=false;
            ModHook.OnGameLoadedInit-=Reset;
            if(PhoneClientList.DialogFuncs.TryGetValue(DialogId,out var handler) && handler==Answer)
                PhoneClientList.DialogFuncs.Remove(DialogId);
            if(PlayerStore.HasInstance && PlayerStore.Instance.PhoneClientDict!=null &&
                PlayerStore.Instance.PhoneClientDict.TryGetValue(Number,out var client) && client.dialogFuncId==DialogId)
                PlayerStore.Instance.PhoneClientDict.Remove(Number);
            Reset();
        }

        // Use the same number directory and contact list as the mining supplier.
        // StartPhoneDialog sets dialedBefore only after establishing a call. Mirror that
        // flag in shop data in case a later load rebuilds the native phone directory.
        internal static void Tick()
        {
            if(!enabled || !HeatRuntime.Ready || !PlayerStore.HasInstance)return;
            var numbers=PlayerStore.Instance.PhoneClientDict;
            if(numbers==null || Conflicting)return;
            numbers.TryGetValue(Number,out var client);
            if(!HandKit.ArtisanOpen)
            {
                if(client!=null)numbers.Remove(Number);
                if(contact!=null)Reset();
                return;
            }
            if(client==null)
            {
                client=new StorePhoneClient{dialogFuncId=DialogId,locID=DialogId,
                    displayName=MarketPanel.L("paint_phone_name"),phoneState=StorePhoneClient.PhoneState.Regular,
                    phoneClientType=StorePhoneClient.PhoneClientType.Supplier,cooldownDuration=1};
                numbers.Add(Number,client);
            }
            if(!ReferenceEquals(contact,client))
            {
                quote=null;
                contact=client;
                remembered=ModHelper.GetModData(ModEntry.Id,Dialed,"")=="1";
                if(remembered)client.dialedBefore=true;
                if(Ordered(Today))client.UseService();
            }
            if(client.dialedBefore && !remembered)
            {
                ModHelper.SetModData(ModEntry.Id,Dialed,"1");
                remembered=true;
            }
        }

        private static int Today=>StoreStation.GetDayCounter();
        private static bool Ordered(int day)=>ModHelper.GetModData(ModEntry.Id,LastOrder,"")==day.ToString(CultureInfo.InvariantCulture);
        private static bool Current(StorePhoneClient client)=>enabled && HandKit.ArtisanOpen &&
            ReferenceEquals(contact,client) && !Conflicting &&
            PlayerStore.Instance.PhoneClientDict.TryGetValue(Number,out var active) && ReferenceEquals(active,client);
        private static Dialogue Reply(string key)=>new Dialogue().SetText(MarketPanel.L("paint_phone_name"),MarketPanel.L(key));
        private static Dialogue Call(StorePhoneClient client)
        {
            int session=++callId;
            quote=null;
            // EndConversation hides the speech bubbles. The supplier's last line
            // must also release the handset, as MiningRegular does. A delayed
            // end action from an interrupted call must not drop a later call.
            void HangUp()
            {
                var phone=PhoneUIManager.Instance;
                if(session==callId && phone!=null && ReferenceEquals(phone.currentPhoneClient,client))
                {
                    callId++;
                    phone.OnPhoneDialogEnd(true);
                }
            }
            Dialogue Finish(string key)=>Reply(key).SetEndAction(HangUp);
            if(!Current(client))return Finish("paint_phone_locked");
            int day=Today;
            if(Ordered(day))return Finish("paint_phone_limit");
            var offer=Reply("paint_phone_quote");
            quote=offer;
            var yes=new Dialogue().SetText("PLAYER",MarketPanel.L("paint_phone_buy"));
            var no=new Dialogue().SetText("PLAYER",MarketPanel.L("paint_phone_cancel")).SetEndAction(HangUp);
            // SelectChoice runs the chosen action before following the PLAYER reply.
            offer.AddChoice(ItemDirectory.CreateEmptyItem("cs_skin_paint_order").SetSpriteAndShapeFromMod(ModEntry.Id,WorkshopVisitors.RefillSprite),
                "","",yes,()=>{
                    if(quote!=offer)return;
                    quote=null;
                    var ui=DialoguePhoneUIManager.Instance;
                    // The dialogue can still point at this offer after a manual hang-up.
                    var phone=PhoneUIManager.Instance;
                    yes.nextDialogue=Finish(phone!=null && ReferenceEquals(phone.currentPhoneClient,client) &&
                        ui!=null && ui.GetCurrentDialog()==offer && Current(client) && day==Today
                        ? Deliver(client,day) : "paint_phone_retry");
                },null);
            offer.AddChoice(ItemDirectory.CreateEmptyItem("cs_skin_paint_decline").SetSpriteAndShapeFromMod(ModEntry.Id,"paint_phone_card"),
                "","",no,()=>{if(quote==offer)quote=null;},null);
            return offer;
        }

        private static string Deliver(StorePhoneClient client,int day)
        {
            if(delivering)return "paint_phone_retry";
            if(Ordered(day))return "paint_phone_limit";
            var shop=PlayerStore.Instance;
            if(shop.playerCash<Price)return "paint_phone_cash";
            if(EmporiumEntry.Instance==null || EmporiumEntry.Instance.backInvinvElement==null ||
                DirectoryMaster.GetFactory<GameItem>(WorkshopVisitors.Paint)==null)return "paint_phone_retry";
            delivering=true;
            try
            {
                var back=EmporiumEntry.Instance.backInvinvElement;
                var can=ModHelper.SpawnItem(WorkshopVisitors.Paint);
                if(can==null || can.identifier!=WorkshopVisitors.Paint){can?.Destroy();return "paint_phone_retry";}
                var slot=back.TryFindOneValidInventorySlot(can);
                if(slot==null || slot.numTransfer<=0){can.Destroy();return "paint_phone_full";}
                // The native method destroys rejected items and returns void. Verify
                // this very can, even if another identical refill is already on the table.
                shop.AddDirectToWeightedTable(can,true);
                if(!back.childItems.Contains(can) || !GeneralHelper.IsItemOwned(can))return "paint_phone_full";
                shop.playerCash-=Price;
                ModHelper.SetModData(ModEntry.Id,LastOrder,day.ToString(CultureInfo.InvariantCulture));
                client.UseService();
                return "paint_phone_done";
            }
            finally{delivering=false;}
        }
    }

    // Native contacts normally localize through a game-only ClientName table.
    [HarmonyPatch(typeof(StorePhoneClient),nameof(StorePhoneClient.GetLocalizedDisplayName))]
    internal static class PaintPhoneName
    {
        internal static bool Prefix(StorePhoneClient __instance,ref string __result)
        {
            if(__instance.dialogFuncId!=PaintPhone.DialogId)return true;
            __result=MarketPanel.L("paint_phone_name");
            return false;
        }
    }
}
