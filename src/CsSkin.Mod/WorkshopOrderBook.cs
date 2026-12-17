using System.Collections.Generic;
using System.Linq;
using HarmonyLib;

namespace CsSkin.Mod
{
    internal static class WorkshopOrderBook
    {
        internal const string Id="cs_skin_workshop_order_book";
        private const string Stationery="cs_skin_stationery";
        private static CustomUIWindow? stationeryPanel;
        private static System.Action? resumeStationery;
        private static void ForgetStationery(){stationeryPanel=null;resumeStationery=null;}
        internal const string Atlas="Items/items_misc", Sprite="manual1";
        internal const string FolderSprite="work_order_folder", TraySprite="portable_coating_tray";
        private const string Issued="order_book_issued_v1";
        internal const string Sign="cs_skin_coating_workshop_sign", Kit="cs_skin_starter_hand_kit";
        internal const string PhoneCard="cs_skin_paint_phone_card";
        private const string CardSprite="paint_phone_card";
        private static PaperUI? contact;
        private static readonly string[] Bundle={Id,Sign,Kit,PhoneCard};
        private static string IssuedKey(string id)=>id==Id?Issued:id+"_issued_v1";
        private static bool PreviouslyIssued(string id)=>ModHelper.GetModData(ModEntry.Id,IssuedKey(id),"")=="1";
        private static bool MayClaimBook=>HandKit.ArtisanOpen || PreviouslyIssued(Id) || HandKit.HasOrderHistory ||
            ModHelper.GetModData(ModEntry.Id,"book_wait_notice","")=="1";
        private static ModItemDirectory? directory;
        private static bool pending, issuing, observedLicence;
        private static int retryAfter;
        private static bool retryScheduled;
        // A blocked gift stays off-grid until the same native fit check used by TryAcceptAll succeeds.
        private static readonly Dictionary<string,GameItem> waitingGifts=new Dictionary<string,GameItem>();
        private static void ClearWaitingGifts()
        {
            foreach(var item in waitingGifts.Values)if(item.parentInventory==null)item.Destroy();
            waitingGifts.Clear();
        }
        private static int PlateRate=>PlayerStore.HasInstance?CsSkin.Core.WorkshopRank.Rate(PlayerStore.Instance.ModData()):12;
        private static string SignSprite=>PlateRate==5?"coating_workshop_sign_master":PlateRate==8?"coating_workshop_sign_skilled":"coating_workshop_sign";
        private static string SignDescription=>PlateRate==5?"master_sign_desc":PlateRate==8?"rank_sign_desc":"licence_sign_desc";
        private static int displayedRate;

        internal static void Enable()
        {
            pending=HeatRuntime.Ready;
            ModHook.OnGameLoadedInit+=BeginLoad;
            ModHook.OnModItemDirectoryInit+=Register;
            var existing=UnityEngine.Object.FindObjectOfType<ModItemDirectory>();
            if(existing!=null && existing.factoryDictionary!=null)Register(existing);
            ModHelper.AddAfterhourLocation(ModEntry.Id,Stationery,()=>MarketPanel.L("book_counter"),
                buildPanel:BuildCounter,imageKey:ModEntry.Id+":coating_workshop_sign",isDiscovered:()=>true,isAvailable:()=>true);
        }
        internal static void Disable()
        {
            CloseContact();
            ModHook.OnGameLoadedInit-=BeginLoad;
            ModHook.OnModItemDirectoryInit-=Register;
            foreach(var id in Bundle)directory?.Remove(id);
            directory?.Remove(WorkshopVisitors.Paint);
            directory?.Remove(ShelfJar.Id);
            directory?.Remove(LoopMixer.Id);
            directory?.Remove(TradeCase.Id);
            ForgetStationery();
            ClearWaitingGifts();directory=null;pending=false;retryScheduled=false;
            ModHelper.RemoveAfterhourLocations(ModEntry.Id);
        }
        private static void Register(ModItemDirectory items)
        {
            items.Set(Id,Create);
            items.Set(WorkshopVisitors.Paint,WorkshopVisitors.CreatePaint);
            items.Set(ShelfJar.Id,ShelfJar.Create);
            items.Set(LoopMixer.Id,LoopMixer.Create);
            items.Set(TradeCase.Id,TradeCase.Create);
            items.Set(Sign,()=>CreateEquipment(true));
            items.Set(Kit,()=>CreateEquipment(false));
            items.Set(PhoneCard,CreateContact);
            directory=items;
        }
        private static GameItem CreateContact()
        {
            var item=ItemDirectory.CreateEmptyItem(PhoneCard).SetSpriteAndShapeFromMod(ModEntry.Id,CardSprite);
            item.name=MarketPanel.L("paint_phone_card");
            item.shortDescription=MarketPanel.L("paint_phone_desc");
            item.unitValue=0;
            item.SetGameItemType("DOCUMENT");
            item.EnableTag("DOCUMENT",false);
            item.EnableTag("IMPORTANT_TAG",false);
            AudioHelper.InitCartonCard(item);
            item.mayStackItemFunc=(a,b)=>false;
            // As with CardMining, reading the card never initiates a call.
            item.canActivateSlotItemFunc=item.mayActivateSlotItemFunc=(card,inventory,slot)=>true;
            item.onActivateSlotItemFunc=(card,inventory,slot)=>{
                if(contact==null || !contact.IsAlive)
                    contact=HandKit.BindPaperIcons(PaperUI.Create(ModEntry.Id+":paint_contact",ModEntry.Id+":paint_phone_flyer",480,240,ModEntry.Id)
                        .SetChrome(true,true,false,false))
                        .AddPage(MarketPanel.L("paint_phone_name"))
                        .AddLocalizedText(99,20,191,25,"paint_phone_name","title","supplier","left",15)
                        .AddLocalizedText(99,55,202,85,"paint_phone_desc","body","instructions","left",11);
                contact.Show();
            };
            return item;
        }
        private static void CloseContact()
        {
            if(contact?.IsAlive==true)contact.Close();
            contact=null;
        }
        private static GameItem Create()
        {
            var item=ItemDirectory.CreateEmptyItem(Id).SetSpriteAndShapeFromMod(ModEntry.Id,FolderSprite);
            item.name=MarketPanel.L("book_name");
            item.shortDescription=MarketPanel.L("book_desc");
            item.unitValue=0;
            item.EnableTag("IMPORTANT_TAG",false);
            item.EnableTag("DOCUMENT",false);
            item.SetGameItemType("DOCUMENT");
            item.mayStackItemFunc=(a,b)=>false;
            item.mayActivateSlotItemFunc=CanRead;
            item.canActivateSlotItemFunc=CanRead;
            item.onActivateSlotItemFunc=(paper,inventory,slot)=>{if(CanRead(paper,inventory,slot))HandKit.ReadPhysicalFolder();};
            return item;
        }
        private static GameItem CreateEquipment(bool sign)
        {
            var item=ItemDirectory.CreateEmptyItem(sign?Sign:Kit);
            if(sign)item.SetSpriteAndShapeFromMod(ModEntry.Id,SignSprite);
            else item.SetSpriteAndShapeFromMod(ModEntry.Id,TraySprite);
            item.name=MarketPanel.L(sign?"licence_sign":"licence_kit");
            item.shortDescription=MarketPanel.L(sign?SignDescription:"licence_kit_desc");
            item.unitValue=0;
            item.EnableTag("IMPORTANT_TAG",false);
            item.mayStackItemFunc=(a,b)=>false;
            if(sign)ShowcaseHelper.InitShowcaseSpecialItem(item,HandKit.ArtisanId);
            if(!sign)
            {
                item.mayActivateSlotItemFunc=CanUseKit;
                item.canActivateSlotItemFunc=CanUseKit;
                item.onActivateSlotItemFunc=(kit,inventory,slot)=>{if(CanUseKit(kit,inventory,slot))HandKit.UseCoatingTray();};
            }
            return item;
        }
        private static bool CanUseKit(GameItem item,GameInventory inventory,SlotMarker slot)=>
            HandKit.ArtisanOpen && GeneralHelper.IsItemOwned(item);
        internal static bool SignDisplayed=>HandKit.ArtisanOpen && EmporiumEntry.Instance?.showcaseElement!=null &&
            ShowcaseHelper.IsShowcaseContainItemById(Sign);
        private static bool CanRead(GameItem item,GameInventory inventory,SlotMarker slot)=>
            HeatRuntime.Ready && PlayerStore.HasInstance && GeneralHelper.IsItemOwned(item) && HealthData.CanRead();
        internal static bool IsBook(GameItem item)=>item!=null && item.identifier==Id;

        internal static void RestoreIssuedArt(List<SaveItemNode> nodes)
        {
            // Native decode restores the saved sprite paths over the current factory's
            // mod-sprite flag. Keep saved shapes, orientation and inventory graph intact.
            foreach(var node in nodes)
            {
                // DecodeNodesInternal otherwise overwrites factory text with the language of the old save.
                if(ItemText(node.identifier,out string name,out string description))
                {
                    node.name=name;
                    node.shortDescription=description;
                }
                if(node.identifier==Id && node.spriteAtlasPath==Atlas && node.spritePath==Sprite)
                    node.spritePath=FolderSprite;
                else if(node.identifier==Kit && node.spriteAtlasPath=="Items/items_tool2" && node.spritePath=="toolbox_old")
                    node.spritePath=TraySprite;
                else if(node.identifier==TradeCase.Id)
                    node.spritePath=TradeCase.Sprite;
                else if(node.identifier==ShelfJar.Id || node.identifier==WorkshopVisitors.Paint)
                    node.spritePath=node.identifier==ShelfJar.Id?ShelfJar.Sprite:WorkshopVisitors.RefillSprite;
                else continue;
                node.spriteAtlasPath=ModEntry.Id;
            }
        }
        private static bool ItemText(string id,out string name,out string description)
        {
            string nameKey,descriptionKey;
            switch(id)
            {
                case Id: nameKey="book_name";descriptionKey="book_desc";break;
                case Sign: nameKey="licence_sign";descriptionKey=SignDescription;break;
                case Kit: nameKey="licence_kit";descriptionKey="licence_kit_desc";break;
                case PhoneCard: nameKey="paint_phone_card";descriptionKey="paint_phone_desc";break;
                case TradeCase.Id: nameKey="case_name";descriptionKey="case_desc";break;
                case ShelfJar.Id: nameKey="shelf_name";descriptionKey="shelf_desc";break;
                case LoopMixer.Id: nameKey="mixer_name";descriptionKey="mixer_desc";break;
                case WorkshopVisitors.Paint: nameKey="visits_refill";descriptionKey="visits_refill_desc";break;
                default: name=description="";return false;
            }
            name=MarketPanel.L(nameKey);description=MarketPanel.L(descriptionKey);return true;
        }
        internal static bool Protected(GameItem item)=>item!=null && (IsBook(item) || item.identifier==Kit || item.identifier==Sign || item.identifier==PhoneCard || item.identifier==ShelfJar.Id || item.identifier==TradeCase.Id);
        internal static bool ContainsBook(GameItem item)=>Protected(item) || item!=null && item.FindAllChildItems().Any(Protected);
        private static bool Present(string id)=>PlayerStore.Instance.FindAllItem(false).Any(item=>item.identifier==id);
        internal static bool HasOwnedKit=>PlayerStore.Instance.FindAllItem(false).Any(item=>
            item.identifier==Kit && GeneralHelper.IsItemOwned(item));
        private static bool Ready=>HeatRuntime.Ready && PlayerStore.HasInstance &&
            EmporiumEntry.Instance!=null && WorkshopInventory.Main!=null &&
            (ItemMouseDragHandler.current==null || !ItemMouseDragHandler.current.IsDraggingItem);

        private static void BeginLoad(){CloseContact();ForgetStationery();ClearWaitingGifts();pending=false;retryScheduled=false;observedLicence=false;displayedRate=0;}
        internal static void ResetDelivery(string _){ClearWaitingGifts();RetryDelivery();}
        internal static void RetryDelivery(){retryScheduled=false;pending=true;}
        internal static void LicencePurchased(){RetryDelivery();Tick();}
        internal static void Tick()
        {
            if(!HeatRuntime.Ready || !PlayerStore.HasInstance)return;
            resumeStationery?.Invoke();
            bool licensed=HandKit.ArtisanOpen;
            if(!pending && licensed==observedLicence && displayedRate==PlateRate)return;
            if(retryScheduled && unchecked(System.Environment.TickCount-retryAfter)<0)return;
            if(!Ready || EmporiumEntry.Instance.backInvinvElement==null)return;
            retryScheduled=false;
            observedLicence=licensed;
            displayedRate=HandKit.NetworkRate;
            pending=false;
            foreach(var item in PlayerStore.Instance.FindAllItem(false))
            {
                if(ItemText(item.identifier,out string name,out string description))
                {
                    item.name=name;item.shortDescription=description;
                }
                if(item.identifier==Sign && !item.IsTag("SHOWCASE_SPECIAL_ITEM_TAG"))ShowcaseHelper.InitShowcaseSpecialItem(item,HandKit.ArtisanId);
                if(item.identifier==Id)item.EnableTag("DOCUMENT",false);
                string sprite=item.identifier==Id?FolderSprite:item.identifier==Kit?TraySprite:item.identifier==Sign?SignSprite:item.identifier==ShelfJar.Id?ShelfJar.Sprite:item.identifier==WorkshopVisitors.Paint?WorkshopVisitors.RefillSprite:item.identifier==TradeCase.Id?TradeCase.Sprite:"";
                if(sprite.Length!=0 && (!item.useSpriteFromMod || item.spriteAtlasPath!=ModEntry.Id || item.spritePath!=sprite))
                {
                    if(item.identifier==Id || item.identifier==Kit || item.identifier==TradeCase.Id)
                    {
                        // Preserve the filed item's saved position, rotation and occupied cells.
                        item.useSpriteFromMod=true;
                        item.SetSprite(ModEntry.Id,sprite);
                    }
                    else item.SetSpriteAndShapeFromMod(ModEntry.Id,sprite);
                }
            }
            foreach(string id in Bundle)
            {
                if(PreviouslyIssued(id) || !(id==Id?MayClaimBook:HandKit.ArtisanOpen))continue;
                if(id==PhoneCard && PaintPhone.Conflicting)continue;
                string result=Deliver(id,true);
                if(result=="gift_wait" || result=="book_wait")
                {
                    retryScheduled=pending=true;
                    retryAfter=unchecked(System.Environment.TickCount+3000);
                    if(result=="gift_wait" && ModHelper.GetModData(ModEntry.Id,"gift_wait_notice","")!="1")
                    {
                        PlayerStore.Instance.AddNightLog(MarketPanel.L(result));
                        ModHelper.SetModData(ModEntry.Id,"gift_wait_notice","1");
                    }
                }
            }
        }
        internal static string Claim(string id=Id)=>Deliver(id,false);
        private static string Deliver(string id,bool gift)
        {
            if(!Ready || issuing)return "book_wait";
            issuing=true;
            try
            {
                if(!Bundle.Contains(id) || (id==PhoneCard && !gift))return "book_wait";
                if(Present(id))
                {
                    if(waitingGifts.TryGetValue(id,out var unused))
                    {
                        waitingGifts.Remove(id);
                        unused.Destroy();
                    }
                    ModHelper.SetModData(ModEntry.Id,IssuedKey(id),"1");
                    return id==Id?"book_owned":"licence_owned";
                }
                if(!(id==Id?MayClaimBook:HandKit.ArtisanOpen))return "licence_gate";
                if(!gift && !PreviouslyIssued(id))return "gift_wait";
                // A scene switch can leave the registered factories usable after their original
                // Unity component has gone away. SpawnItem alone may return a dummy for an unknown ID.
                if(DirectoryMaster.GetFactory<GameItem>(id)==null)return "book_wait";
                var item=gift && waitingGifts.TryGetValue(id,out var waiting)?waiting:ModHelper.SpawnItem(id);
                if(item==null || item.identifier!=id){item?.Destroy();return "book_wait";}
                if(gift)
                {
                    var back=EmporiumEntry.Instance.backInvinvElement;
                    var slot=back.TryFindOneValidInventorySlot(item);
                    if(slot==null || slot.numTransfer<=0)
                    {
                        waitingGifts[id]=item;
                        return "gift_wait";
                    }
                    waitingGifts.Remove(id);
                    PlayerStore.Instance.AddDirectToWeightedTable(item,true);
                    if(!back.childItems.Any(delivered=>delivered.identifier==id && GeneralHelper.IsItemOwned(delivered)))return "book_wait";
                }
                else
                {
                    ModHelper.SetItemOwnerShip(item,true);
                    var grid=WorkshopInventory.Main;
                    if(GraphUtils.TryAcceptAll(grid,item,1)!=0)
                    {
                        if(item.parentInventory==null)item.Destroy();
                        return id==Id?"book_full":"licence_full";
                    }
                }
                ModHelper.SetModData(ModEntry.Id,IssuedKey(id),"1");
                if(gift)return "gift_delivered";
                return id==Id?"book_delivered":id==Sign?"sign_delivered":"kit_delivered";
            }
            finally{issuing=false;}
        }
        private static void BuildCounter(CustomUIBuilder builder)
        {
            // MapUIManager adds its Return button to this very panel after BuildPanel.
            // Destroying it leaves the player outside with no way to go home.
            var panel=stationeryPanel=builder.Handle;
            resumeStationery=null;
            bool licensed=HandKit.ArtisanOpen;
            bool claims=Ready && (MayClaimBook || Present(Id));
            bool Here()=>panel==stationeryPanel && panel.IsAlive && ModHelper.GetCurrentAfterhourLocationId()==Stationery;
            void Visit(System.Action open,System.Func<bool> visible)
            {
                if(!Here() || !panel.IsVisible)return;
                open();
                if(!visible())return;
                resumeStationery=()=>{
                    if(!Here()){ForgetStationery();return;}
                    if(visible())return;
                    resumeStationery=null;
                    if(!licensed && HandKit.ArtisanOpen)
                    {
                        panel.Get("wilde_open")?.SetVisible(false);
                        var gate=panel.Get("licence_gate");
                        if(claims)gate?.SetVisible(false);
                        else gate?.SetText(MarketPanel.L("book_collect_hint"));
                    }
                    panel.Show();
                };
                panel.Hide();
            }
            builder.SetCloseOnEscape(false).OnClose(()=>{if(panel==stationeryPanel)ForgetStationery();});
            var close=panel.frame?.closeButton;
            if(close!=null)
            {
                close.onClick.RemoveListener(panel.Close);
                close.onClick.AddListener(()=>{if(Here() && panel.IsVisible)ModHelper.ReturnFromAfterhour(true);});
            }
            if(!licensed)builder.AddLabel(MarketPanel.L("licence_gate"),"licence_gate").AddButton(MarketPanel.L("wilde_open"),()=>{
                if(!HandKit.ArtisanOpen)Visit(ModHelper.OpenWildNetwork,()=>WildNetworkUI.IsOpen);
            },"wilde_open");
            if(HandKit.HasOrderHistory && HealthData.CanRead())builder.AddButton(MarketPanel.L("licence_records"),()=>{
                if(HealthData.CanRead())Visit(HandKit.OpenBookPage,()=>HandKit.StationeryRecordsOpen || WildNetworkUI.IsOpen);
            });
            if(!claims)return;
            builder.AddLabel(MarketPanel.L("book_collect_hint"),"claim_status");
            foreach(string id in Bundle)
            {
                if(id==PhoneCard || !PreviouslyIssued(id) || (id!=Id && !HandKit.ArtisanOpen) || Present(id))continue;
                builder.AddButton(MarketPanel.L(id==Id?"book_claim":id==Sign?"licence_claim_sign":"licence_claim_kit"),()=>{
                    if(!Here() || !panel.IsVisible)return;
                    string message=MarketPanel.L(Claim(id));
                    var status=builder.Handle?.Get("claim_status");
                    if(status!=null)status.SetText(message);
                });
            }
        }
        internal static void Shortcut()
        {
            if(!Ready)return;
            HandKit.ShortcutSettings();
        }
    }

    [HarmonyPatch(typeof(StartOfDayUIManager),nameof(StartOfDayUIManager.InitPanel))]
    internal static class LegacyGiftNotices
    {
        // Older shops saved the localized sentence, including the item name used at the time.
        private static readonly HashSet<string> Delivered=new HashSet<string>(System.StringComparer.Ordinal)
        {
            "Delivered to your shop back counter: Workshop order book.",
            "Delivered to your shop back counter: Workshop order folder.",
            "Delivered to your shop back counter: Coating workshop sign.",
            "Delivered to your shop back counter: Coating hand kit.",
            "Delivered to your shop back counter: Portable coating tray.",
            "已送到店内后柜台：涂装工单夹。",
            "已送到店内后柜台：涂装匠执业灯牌。",
            "已送到店内后柜台：涂装手工套件。",
            "已送到店内后柜台：便携涂装盘。"
        };

        internal static void Prefix()=>PlayerStore.Instance.nightLogs.RemoveAll(Delivered.Contains);
    }

    [HarmonyPatch(typeof(PlayerStore),nameof(PlayerStore.CanSellThisItem))]
    internal static class BookSale
    {
        internal static void Postfix(GameItem __0,ref bool __result)
        { if(__result && WorkshopOrderBook.ContainsBook(__0))__result=false; }
    }

    [HarmonyPatch(typeof(VendingMachineHelper),nameof(VendingMachineHelper.CheckSoldItem))]
    internal static class BookVending
    {
        internal static void Prefix(ref System.Collections.Generic.List<GameItem> __1)
        {
            if(__1!=null && __1.Any(WorkshopOrderBook.ContainsBook))
                __1=__1.Where(item=>!WorkshopOrderBook.ContainsBook(item)).ToList();
        }
    }

    [HarmonyPatch(typeof(SalvageHelper),nameof(SalvageHelper.CanSalvage))]
    internal static class BookSalvage
    {
        internal static void Postfix(GameItem __1,ref bool __result)
        { if(__result && WorkshopOrderBook.ContainsBook(__1))__result=false; }
    }

    [HarmonyPatch(typeof(GameItem),nameof(GameItem.CanTarget))]
    internal static class BookToolTarget
    {
        internal static void Postfix(GameItem __0,ref bool __result)
        { if(__result && WorkshopOrderBook.Protected(__0))__result=false; }
    }
}
