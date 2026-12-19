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
    }
}
