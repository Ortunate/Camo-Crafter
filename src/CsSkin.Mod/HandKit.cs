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

        // Self-funded contracts and the registration jig still require the original cutter.
        private static bool Eligible(GameItem item) =>
            item != null && item.spritePath == BoxCutterTreatment.SpriteName && FreeEligible(item);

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
            if(!FreeEligible(item)){Open();return;}
            TreatmentPreview(item,stripe);
        }

        private static void TreatmentPreview(GameItem item,bool stripe)
        {
            var session=FreeOrder(item);
            var b=treatment.Open("proof_title",512,344);
            var source=RenderHandler.LoadFromAtlas(item.spriteAtlasPath,item.spritePath);
            var state=session.Preview(stripe);
            bool visible=TreatmentImages(b,item,source,state);
            bool stockValid=HandKitStock.Read(Ledger(),out var stock);
            b.AddLabel(item.name+" #"+item.uniqueId,"piece")
                .AddLabel(L("skin_harbor_teal"),"color")
                .AddLabel(L("kit_before"),"before").AddLabel(L(stripe?"kit_stripe":"kit_full"),"after")
                .AddLabel(stockValid?L("proof_reserve",stock.Marks,BoxCutterTreatment.TinCapacity):L("kit_invalid"),"reserve")
                .AddLabel(L("proof_cost",session.Dose,WearCalculator.Format(state.WearUnits)),"status");
            bool current()=>treatment.Handle==b.Handle && b.Handle.IsAlive && b.Handle.IsVisible;
            void change(){if(current())Select(item,!stripe);}
            b.AddButton(L(stripe?"proof_unmask":"kit_clip"),change,"mask");
            void block(string key)
            {
                session.Cancel();
                b.Handle.Get("status")?.SetText(key=="kit_unavailable"?L(key,session.Dose):L(key));
                b.Handle.Get("apply")?.SetInteractable(false);
            }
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
            else if(!FreeEligible(item))block("kit_changed");
            else if(!stock.TryReserve(tickets.Day,1,session.Dose,out _))block("kit_unavailable");
        }

        private static bool TreatmentImages(CustomUIBuilder b,GameItem item,Sprite source,ItemSkinState state)
        {
            if(source==null || !FreeCoating.Supports(item.spriteAtlasPath,item.spritePath))return false;
            int width=(int)source.rect.width,height=(int)source.rect.height;
            if(item.spritePath=="crowbar"
                ? width!=CrowbarSurface.Width || height!=CrowbarSurface.Height
                : MeleeSurface.Find(item.spritePath,item.spriteAtlasPath,width,height)==null)return false;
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
                .AddLabel(L("kit_receipt",L(saved.KeepStripe?"kit_stripe":"kit_full"),stock.Marks,FreeCoating.Dose(item.spritePath)),"status")
                .AddButton(L("close"),b.Handle.Close,"cancel");
            FinishDesk(b,"proof");
        }
    }
}
