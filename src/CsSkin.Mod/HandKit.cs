using System;
using System.Collections.Generic;
using CsSkin.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UiTrigger = UnityEngine.EventSystems.EventTrigger;

namespace CsSkin.Mod
{
    internal static partial class HandKit
    {
        private const string LedgerKey = "hand_kit_stock_v1";
        private static CustomUIWindow? window;
        private static readonly List<string> pins = new List<string>();
        private static bool dragging;
        private static string L(string key, params object[] args) => MarketPanel.L(key, args);
        private static string Ledger() => ModHelper.GetModData(ModEntry.Id, LedgerKey, "");

        private sealed class Counter : IHandKitCounter
        {
            private readonly GameItem item;
            internal Counter(GameItem item) { this.item = item; }
            public int Day => StoreStation.GetDayCounter();
            public bool Eligible => HandKit.Eligible(item);
            public string ItemState { get => ModEntry.Raw(item); set => ModEntry.Write(item, value); }
            public string Stock { get => Ledger(); set => ModHelper.SetModData(ModEntry.Id, LedgerKey, value); }
        }

        private static bool Eligible(GameItem item)
        {
            if (!ArtisanOpen || item == null || item.isDebugMenu ||
                !GeneralHelper.IsItemOwned(item) || item.IsTag(GeneralHelper.DISPLAY_ONLY_TAG) || item.unitCount != 1 ||
                item.spritePath != BoxCutterTreatment.SpriteName || item.spriteAtlasPath != BoxCutterTreatment.Atlas ||
                WorkshopTicket.HoldsDailyBench(tickets) || Transactions.IsQuoted(item) || DisplayHold(item,false)) return false;
            var grid = WorkshopInventory.Main;
            if (grid == null || item.parentInventory != grid || !grid.childItems.Contains(item)) return false;
            var pair=StationPair.Current(PlayerStore.Instance.ModData());
            if(pair?.Step==PairStep.Booked && pair.Cutter==item.uniqueId) return false;
            var raw = ModEntry.Raw(item);
            return raw == "" || ItemSkinState.Decode(raw)?.SkinId == "";
        }

        private static void Reset()
        {
            window = null;
            dragging = false;
            foreach (string key in pins) SpriteRenderer.Unpin(key);
            pins.Clear();
        }

        internal static void Close(string _) => Close();
        internal static void Close()
        {
            if (window != null && window.IsAlive) window.Close();
            else Reset();
        }

        private static CustomUIBuilder Card()
        {
            Close();
            var builder = CustomUIManager.Window("cs_skin.hand_kit", L("kit_title"), CustomUIManager.LAYER_PAPER)
                .SetSize(540, 435).SetDraggable(true).SetCloseOnEscape().OnClose(Reset);
            window = builder.GetWindow();
            return builder;
        }

        internal static void Open()
        {
            if (!HeatRuntime.Ready || !PlayerStore.HasInstance) return;
            if(!ArtisanOpen){OpenBookPage();return;}
            OpenWorkbench();
        }

        private static void Register(CustomUIElement element, EventTriggerType kind, Action action)
        {
            var node = element.Rect.gameObject;
            var trigger = node.GetComponent<UiTrigger>() ?? node.AddComponent<UiTrigger>();
            var entry = new UiTrigger.Entry { eventID = kind };
            entry.callback.AddListener(_ => action());
            trigger.triggers.Add(entry);
        }

        private static void Select(GameItem item,bool stripe=false)
        {
            if(!Eligible(item)){Open();return;}
            TreatmentPreview(item,stripe);
        }

        private static void TreatmentPreview(GameItem item,bool stripe)
        {
            var session=new HandKitOrder(new Counter(item));
            var b=treatment.Open("proof_title",512,344);
            var source=RenderHandler.LoadFromAtlas(item.spriteAtlasPath,item.spritePath);
            var state=session.Preview(stripe);
            bool visible=TreatmentImages(b,item,source,state);
            bool stockValid=HandKitStock.Read(Ledger(),out var stock);
            b.AddLabel(item.name+" #"+item.uniqueId,"piece")
                .AddLabel(L("skin_harbor_teal"),"color")
                .AddLabel(L("kit_before"),"before").AddLabel(L(stripe?"kit_stripe":"kit_full"),"after")
                .AddLabel(stockValid?L("proof_reserve",stock.Marks,BoxCutterTreatment.TinCapacity):L("kit_invalid"),"reserve")
                .AddLabel(L("proof_cost",BoxCutterTreatment.Dose,WearCalculator.Format(state.WearUnits)),"status");
            bool current()=>treatment.Handle==b.Handle && b.Handle.IsAlive && b.Handle.IsVisible;
            void change(){if(current())Select(item,!stripe);}
            b.AddButton(L(stripe?"proof_unmask":"kit_clip"),change,"mask");
            void block(string key){b.Handle.Get("status")?.SetText(L(key));b.Handle.Get("apply")?.SetInteractable(false);}
            void apply()
            {
                if(!current())return;
                try
                {
                    var outcome=session.Confirm(stripe);
                    if(outcome==HandKitResult.Applied){HandReceipt(item);return;}
                    block(outcome==HandKitResult.Changed?"kit_changed":"kit_unavailable");
                }
                catch(Exception ex){ModEntry.Warning("Hand kit confirmation: "+ex.Message);block("kit_changed");}
            }
            b.AddButton(L("kit_apply"),apply,"apply").AddButton(L("kit_cancel"),b.Handle.Close,"cancel");
            FinishDesk(b,"proof");
            if(!visible || !stockValid)block("kit_invalid");
            else if(!Eligible(item) || !stock.TryBook(tickets.Day,out _))block("kit_unavailable");
        }

        private static bool TreatmentImages(CustomUIBuilder b,GameItem item,Sprite source,ItemSkinState state)
        {
            if(source==null || source.rect.width!=64 || source.rect.height!=16)return false;
            b.AddImage(source,192,48,"original");
            var result=SpriteRenderer.Preview(item,source,state,out var key);
            if(key.Length==0)return false;
            treatment.Pins.Add(key);
            b.AddImage(result,192,48,"finished");return true;
        }

        private static void HandReceipt(GameItem item)
        {
            var saved=ModEntry.State(item);
            if(saved==null || !HandKitStock.Read(Ledger(),out var stock))return;
            var b=treatment.Open("proof_receipt",512,344);
            TreatmentImages(b,item,RenderHandler.LoadFromAtlas(item.spriteAtlasPath,item.spritePath),saved);
            b.AddLabel(item.name+" #"+item.uniqueId,"piece").AddLabel(L("skin_harbor_teal"),"color")
                .AddLabel(L("kit_before"),"before").AddLabel(L(saved.KeepStripe?"kit_stripe":"kit_full"),"after")
                .AddLabel(L("proof_reserve",stock.Marks,BoxCutterTreatment.TinCapacity),"reserve")
                .AddLabel(L("kit_receipt",L(saved.KeepStripe?"kit_stripe":"kit_full"),stock.Marks),"status")
                .AddButton(L("close"),b.Handle.Close,"cancel");
            FinishDesk(b,"proof");
        }
    }
}
