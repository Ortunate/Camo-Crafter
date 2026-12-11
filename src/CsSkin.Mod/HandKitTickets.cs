using System.Collections.Generic;
using System.Linq;
using System;
using CsSkin.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CsSkin.Mod
{
    internal static partial class HandKit
    {
        private sealed partial class TicketCounter : IDepotCounter, IAttendedCounter
        {
            public System.Collections.Generic.Dictionary<string,string> Data=>PlayerStore.Instance.ModData();
            public IOrderVisits Visits=>DailyVisit.Instance;
            public int Day => StoreStation.GetDayCounter();
            public bool Open => PlayerStore.Instance.storeState == PlayerStore.StoreState.OPEN;
            public bool Morning => PlayerStore.Instance.storeState == PlayerStore.StoreState.MORNING;
            public int Cash => PlayerStore.Instance.GetCash();
            public bool InventoryReady => PlayerStore.HasInstance && WorkshopInventory.Main != null;
            public string Record
            {
                get => ModHelper.GetModData(ModEntry.Id, "workshop_ticket_v1", "");
                set => ModHelper.SetModData(ModEntry.Id, "workshop_ticket_v1", value);
            }
            public string Tin { get => Ledger(); set => ModHelper.SetModData(ModEntry.Id, LedgerKey, value); }
            public string SampleBook
            {
                get => ModHelper.GetModData(ModEntry.Id,"workshop_sample_book_v1","");
                set => ModHelper.SetModData(ModEntry.Id,"workshop_sample_book_v1",value);
            }
            internal static GameItem? Find(int id,string sprite=BoxCutterTreatment.SpriteName)
            {
                var grid = WorkshopInventory.Main;
                if (grid == null) return null;
                foreach (var i in grid.childItems)
                    if (i != null && i.uniqueId == id && LooseStock(i,grid,sprite)) return i;
                return null;
            }
            private static bool LooseStock(GameItem i,GameGridInventory grid,string sprite) =>
                        i.parentInventory == grid && i.spritePath == sprite && i.spriteAtlasPath == (sprite==MeshPalette.Sprite?MeshPalette.Atlas:BoxCutterTreatment.Atlas) &&
                        i.unitCount == 1 && !i.isDebugMenu && GeneralHelper.IsItemOwned(i) && !i.IsTag(GeneralHelper.DISPLAY_ONLY_TAG) &&
                        !Transactions.IsQuoted(i) && !ContrabandHelper.IsContraband(i) && !StolenHelper.IsStolenItem(i) && i.MayRemove() &&
                        i.FindAllChildItems().Count == 0;
            public string? PairItem(int id,string sprite) => Find(id,sprite) is GameItem item ? ModEntry.Raw(item) : null;
            public int PairBareBid(int id,string sprite)
            {
                var item=Find(id,sprite);
                if(item==null) return 0;
                bool bypass=Pricing.Bypass;
                Pricing.Bypass=true;
                try
                {
                    long value=item.GetCurrentValue(false,false,true,false,0);
                    return value>0 && value<=224 ? (int)value : 0;
                }
                finally {Pricing.Bypass=bypass;}
            }
            public void PrintPiece(int id,string sprite,ItemSkinState state)
            { var item=Find(id,sprite); if(item!=null) ModEntry.Write(item,state.Encode()); }
            public void DeliverPair(string key,int cutter,int knife)
            {
                var order=StationPair.Current(Data);
                var a=Find(cutter); var b=Find(knife,StationPair.Mate);
                if(order==null || order.Key!=key || a==null || b==null) return;
                WorkshopPickup.Transfer(WorkshopInventory.Main,a,Data,key,b,()=>
                    Open && Day==order.Due && (long)Cash+order.Gross<=int.MaxValue &&
                    StationPair.Current(Data)?.Encode()==order.Encode() && Find(cutter)==a && Find(knife,StationPair.Mate)==b &&
                    ModEntry.Raw(a)==order.Left.Encode() && ModEntry.Raw(b)==order.Right.Encode());
            }
            public string? Item(int id) => Find(id) is GameItem i ? ModEntry.Raw(i) : null;
            public int BareBid(int id)
            {
                var i = Find(id);
                if (i == null) return 0;
                long value = i.GetCurrentValue(false, false, true, false, 0);
                return value >= 1 && value <= 140 ? (int)value : 0;
            }
            public void Coat(int id, ItemSkinState state) => ModEntry.Write(Find(id) ?? throw new InvalidOperationException(), state.Encode());
            public bool Delivered(string order) => WorkshopReceipts.Delivered(PlayerStore.Instance.ModData(), order);
            public bool PaymentPosted(string order) => WorkshopReceipts.PaymentPosted(PlayerStore.Instance.ModData(), order);
            public bool SuppliesPosted(string order, int fee) => WorkshopReceipts.SuppliesPosted(PlayerStore.Instance.ModData(), order, fee);
            public void Deliver(string order, int id)
            {
                var item = Find(id);
                if (item != null) WorkshopPickup.Transfer(WorkshopInventory.Main, item, PlayerStore.Instance.ModData(), order);
            }
            public int PostCash(string order, bool supplies, int delta)
            {
                var store = PlayerStore.Instance;
                return WorkshopReceipts.PostCash(store.ModData(), ref store.playerCash, order, supplies, delta);
            }
        }

        private static readonly TicketCounter tickets = new TicketCounter();
        static partial void RegisterTicketDrop(CustomUIBuilder builder,WorkshopTicket t)
        {
            Register(builder.Last, EventTriggerType.Drop, () => { if (dragging) JobPreview(t, t.Restoration, 1); });
        }
        static partial void RegisterTicketDrag(CustomUIBuilder builder)
        {
            var ticket = builder.Handle.Get("ticket");
            if (ticket != null)
            {
                Register(ticket, EventTriggerType.BeginDrag, () => dragging = true);
                Register(ticket, EventTriggerType.Drag, () => { });
                Register(ticket, EventTriggerType.EndDrag, () => dragging = false);
            }
        }
        private static void OpenRestorationOffer()
        {
            var source = RenderHandler.LoadFromAtlas(BoxCutterTreatment.Atlas, "crowbar");
            if (source == null || source.rect.width != CrowbarSurface.Width || source.rect.height != CrowbarSurface.Height)
            {
                Card().AddLabel(L("kit_invalid")).AddButton(L("close"), Close).Show();
                return;
            }
            try
            {
                var pixels = SpriteRenderer.ReadSprite(source, CrowbarSurface.Width, CrowbarSurface.Height);
                OpenOffer(WorkshopTicket.RestoreCrowbar(tickets.Day, CrowbarRestoration.Capture(pixels)).AtDailyRates());
            }
            catch (Exception ex)
            {
                ModEntry.Warning("Could not read the incoming crowbar: " + ex.Message);
                Card().AddLabel(L("kit_invalid")).AddButton(L("close"), Close).Show();
            }
        }
        private static void OfferCard(WorkshopTicket t)=>RenderAgendaOffer(t);
        private static void ShowTickets()=>AppointmentTab(0);
        private static bool AddSampleImage(CustomUIBuilder b, string name, ItemSkinState state, string label, int scale,List<string>? pagePins=null)
        {
            var source=RenderHandler.LoadFromAtlas(name==MeshPalette.Sprite ? MeshPalette.Atlas : BoxCutterTreatment.Atlas,name);
            if (source == null) return false;
            var result=SpriteRenderer.Preview(null,source,state,out string key,name);
            if (key.Length == 0) return false;
            (pagePins??PagePins(b)??pins).Add(key);
            b.BeginColumn().AddLabel(label).AddImage(result,source.rect.width*scale,source.rect.height*scale).End();
            return true;
        }
        private static bool JobImages(CustomUIBuilder b,WorkshopTicket t,bool clip,int passes,List<string>? pagePins=null)
        {
            var source=RenderHandler.LoadFromAtlas(t.PaletteOrder ? MeshPalette.Atlas : BoxCutterTreatment.Atlas,t.Sprite);
            if(source==null) return false;
            int scale=t.Reference==null && !t.PaletteOrder ? 3 : 2;
            b.BeginRow();
            bool valid=t.Reference==null || AddSampleImage(b,t.Reference.Sprite,t.Reference.State,L("sample_reference",t.Reference.Day),scale,pagePins);
            if (t.Restoration)
                valid = AddSampleImage(b,t.Sprite,CrowbarRestoration.Incoming,L("restore_before"),2,pagePins);
            else
                b.BeginColumn().AddLabel(L("kit_before")).AddImage(source,source.rect.width*scale,source.rect.height*scale).End();
            string label=L(t.Restoration ? (clip ? "restore_patch" : "restore_uniform") : t.Reference==null ? (clip ? "kit_stripe" : "kit_full") : (clip ? "return_band" : "return_full"));
            valid=AddSampleImage(b,t.Sprite,t.Result(clip,passes),t.PaletteOrder ? TintLabel(t.Tint) : label,t.Restoration ? 2 : scale,pagePins) && valid;
            b.End();
            return valid;
        }
        private static void OpenSampleBook(int index=-1)
        {
            RecoverTicket();
            var pages=WorkshopSample.Pages(tickets.SampleBook);
            var b=album.Open("sample_book",510,378);
            if(tickets.Data.ContainsKey(StationPair.BookKey))b.AddButton(L("sheet_pair_tab"),()=>PairBook(-1),"pair");
            if(pages.Count==0)b.AddLabel(L("sample_empty"),"empty").AddButton(L("jobs_title"),ShowTickets,"signlink");
            else
            {
                index=index<0?pages.Count-1:Math.Min(index,pages.Count-1);
                var card=pages[index];
                string method=L(card.State.OldPatch!=null?(card.State.KeepStripe?"restore_patch":"restore_uniform"):
                    card.Sprite=="crowbar"?(card.State.KeepStripe?"return_band":"return_full"):(card.State.KeepStripe?"kit_stripe":"kit_full"));
                if(card.State.Tint!=MeshTint.Standard)method=TintLabel(card.State.Tint);
                b.AddLabel(L("sheet_leaf",index+1,pages.Count),"day").AddLabel(L("sheet_signed",card.Day),"signed")
                    .AddLabel(L("skin_"+card.State.SkinId),"finish").AddLabel(method,"method")
                    .AddLabel(L("album_wear",WearCalculator.Format(card.State.WearUnits)),"wear")
                    .AddLabel(L(card.WalkInCustomer?"daily_walkin":card.State.Tint!=MeshTint.Standard?"palette_owner":
                        card.State.OldPatch!=null?"restore_owner":card.Sprite=="crowbar"?"return_worker":card.OwnerSupplied?"jobs_owner":"jobs_buyer"),"customer");
                var original=RenderHandler.LoadFromAtlas(card.Sprite==MeshPalette.Sprite?MeshPalette.Atlas:BoxCutterTreatment.Atlas,card.Sprite);
                if(original!=null){
                    var painted=SpriteRenderer.Preview(null,original,card.State,out var key,card.Sprite);
                    if(key.Length>0)album.Pins.Add(key);
                    b.AddImage(painted,252,116,"hero");
                }
                if(tickets.Data.TryGetValue(FiledKey+card.Day,out var receipt))b.AddButton(L("slip_records"),()=>FiledSlip(WorkshopTicket.Read(receipt)),"signlink");
                else b.AddButton(L("jobs_title"),ShowTickets,"signlink");
                PinButton(b,card.Encode());
                b.AddButton(L("sample_older"),()=>OpenSampleBook(index-1),"prev");b.Last.SetInteractable(index>0);
                b.AddButton(L("sample_newer"),()=>OpenSampleBook(index+1),"next");b.Last.SetInteractable(index+1<pages.Count);
            }
            FinishDesk(b,"album");
        }
        private static void JobPreview(WorkshopTicket t, bool clip, int passes)
        {
            if (t.Encode() != tickets.Record || t.StartDay != tickets.Day) { ShowTickets(); return; }
            var b=BeginBusiness(11,"sheet_job",TicketName(t),L("sheet_work",passes,WearCalculator.Format(t.Result(clip,passes).WearUnits),t.QuoteGross(clip,passes)),t.Sprite,t.Result(clip,passes));
            
            bool valid=HasBusinessProof(11);
            if(t.Reference!=null)
                valid=AddSampleImage(b,t.Reference.Sprite,t.Reference.State,L("sample_reference",t.Reference.Day),2) && valid;
            if(t.Restoration)
                valid=AddSampleImage(b,t.Sprite,CrowbarRestoration.Incoming,L("restore_before"),2) && valid;
            else
            {
                var original=RenderHandler.LoadFromAtlas(t.PaletteOrder?MeshPalette.Atlas:BoxCutterTreatment.Atlas,t.Sprite);
                if(original!=null)b.AddLabel(L("kit_before")).AddImage(original,original.rect.width*2,original.rect.height*2);
                else valid=false;
            }
            foreach (string line in t.ConfirmationLines(L, clip, passes)) b.AddLabel(line);
            b.AddLabel(TicketFees(t,clip,passes));
            DailyVisit.DescribeStart(b,t,clip,passes);
            bool hasResources = t.HasInputs(tickets,passes) && DailyVisit.Instance.CanReserve("daily",t.StartDay,t.StartDay+passes-1,t.QuoteGross(clip,passes));
            bool available=valid && hasResources && tickets.Open;
            if(!available)b.AddLabel(L(valid?"jobs_unavailable":"kit_invalid"));
            if (!t.PaletteOrder)
                b.AddButton(L(t.Restoration ? (clip ? "restore_uniform" : "restore_patch") : t.Reference==null ? (clip ? "jobs_unclip" : "kit_clip") : (clip ? "return_full" : "return_clip")), () => JobPreview(t, !clip, passes));
            if(t.AllowsSecond) b.AddButton(L(passes == 1 ? "jobs_second" : "jobs_single"), () => JobPreview(t, clip, 3-passes));
            b.AddButton(L(available?"jobs_confirm":"jobs_blocked"), () => TicketAction(() => {
                    if (!t.Start(tickets, clip, passes)) throw new InvalidOperationException("Ticket inputs changed or insufficient.");
                    b.Handle.Close();
                }), "apply").AddButton(L("kit_cancel"),()=>{b.Handle.Close();ShowTickets();},"back").ShowBusiness(11);
            b.Handle.Get("apply")?.SetInteractable(available);
        }
    }
}

