using System;
using System.Globalization;
using CsSkin.Core;
using HarmonyLib;

namespace CsSkin.Mod
{
    internal static class StationHeatEvent
    {
        internal const string Id = "cs_skin_finish_market";

        internal static void Sync()
        {
            if (!HeatRuntime.Ready || !PlayerStore.HasInstance) return;
            var manager = StoreStation.Instance.storeEventManager;
            if (manager == null) return;
            var active = manager.GetActiveEvent(Id);
            var heat = HeatRuntime.Current;
            int day = StoreStation.GetDayCounter();
            if (heat == null || day < heat.CycleStartDay || day >= heat.NextDay)
            {
                if (active != null) manager.DeactivateEvent(active);
                return;
            }

            int lastDay = (int)Math.Min(int.MaxValue, heat.NextDay - 1);
            int remaining = lastDay - day + 1;
            if (active != null && active.startDay != heat.CycleStartDay)
            {
                manager.DeactivateEvent(active);
                active = null;
            }
            var article = active ?? new StoreEvent
            {
                identifier = Id, eventType = StoreEvent.EventType.NORMALE, eventArea = StoreEvent.EventArea.ALL,
                importance = 4, isDurationVisible = true, duration = remaining, cooldown = 0
            };
            SetText(article, heat, lastDay);
            if (active == null) manager.ActivateEvent(article, false, false);
            // Native activation stamps today. Old saves can join the published period midway.
            article.startDay = heat.CycleStartDay;
            article.totalDuration = lastDay - heat.CycleStartDay + 1;
            article.duration = remaining;
            article.currentDay = day - heat.CycleStartDay;
        }

        private static void SetText(StoreEvent article, HeatEventState heat, int lastDay)
        {
            string target = heat.Broad ? MarketPanel.L("pool_" + (int)heat.Selector.Pool!.Value)
                : MarketPanel.L("skin_" + heat.Selector.SkinId);
            string change = ((heat.Multiplier - 1m) * 100m).ToString("+0;-0;0", CultureInfo.InvariantCulture) + "%";
            string scope = heat.Broad ? "pool" : "finish";
            string direction = heat.Multiplier > 1m ? "rise" : "fall";
            article.newsName = MarketPanel.L("heat_" + scope + "_" + direction, target);
            article.displayName = MarketPanel.L("heat_calendar", target, change);
            article.newsDescription = MarketPanel.L("heat_terms", target, change, heat.CycleStartDay, lastDay);
            if (!heat.Broad) article.newsDescription += " " + MarketPanel.L("heat_supply");
            if(heat.Selector.SkinId=="sapphire" && heat.Multiplier>1m)
                article.newsDescription+=" "+MarketPanel.L("crew_article",CrewOrder.SapphireBonus);
        }

        internal static void Remove()
        {
            if (HeatRuntime.Ready && PlayerStore.HasInstance)
                StoreStation.Instance.storeEventManager?.RemoveAllEvent(Id);
        }
    }

    // The station limits its random draws by this count. The continuously running finish cycle has its own clock.
    [HarmonyPatch(typeof(StoreEventManager), nameof(StoreEventManager.GetEventCounter))]
    internal static class HeatEventCapacity
    {
        internal static void Postfix(StoreEventManager __instance, ref int __result)
        {
            if (__result > 0 && __instance.GetActiveEvent(StationHeatEvent.Id) != null) __result--;
        }
    }

    [HarmonyPatch(typeof(NewsUIManager), nameof(NewsUIManager.PopulateUI))]
    internal static class HeatNewspaper
    {
        static void Prefix() => StationHeatEvent.Sync();
    }

    [HarmonyPatch(typeof(AdvCalendarUIManager), nameof(AdvCalendarUIManager.OpenUI))]
    internal static class HeatCalendar
    {
        private static AdvCalendarUIManager? calendar;
        private static int filledDay;
        private static StoreEvent? issue;

        internal static void Prefix(AdvCalendarUIManager __instance)
        {
            if (!HeatRuntime.Ready || !PlayerStore.HasInstance) return;
            HeatRuntime.Refresh();
            StationHeatEvent.Sync();
            calendar = __instance;
            filledDay = StoreStation.GetDayCounter();
            issue = StoreStation.Instance.storeEventManager?.GetActiveEvent(StationHeatEvent.Id);
        }

        internal static bool NeedsRefill(AdvCalendarUIManager view) =>
            calendar == view && HeatRuntime.Ready && PlayerStore.HasInstance &&
            (filledDay != StoreStation.GetDayCounter() ||
             issue != StoreStation.Instance.storeEventManager?.GetActiveEvent(StationHeatEvent.Id));
    }

    [HarmonyPatch(typeof(AdvCalendarUIManager), nameof(AdvCalendarUIManager.OnCalendarButtonClicked))]
    internal static class HeatCalendarTab
    {
        // The report's calendar tab only reveals the existing rows. OpenUI rebuilds them and
        // selects the tab itself. Its prefix records the new snapshot before that nested click.
        internal static bool Prefix(AdvCalendarUIManager __instance)
        {
            if (!HeatCalendar.NeedsRefill(__instance)) return true;
            __instance.OpenUI();
            return false;
        }
    }

    // Vanilla fills this field only for whole-item negotiation modifiers. A coating premium uses its own quote.
    [HarmonyPatch(typeof(CalendarEventElement), nameof(CalendarEventElement.OnPointerClick))]
    internal static class HeatCalendarDetails
    {
        internal static void Postfix(CalendarEventElement __instance)
        {
            if (!__instance.isInvisible && __instance.storeEvent?.identifier == StationHeatEvent.Id)
                AdvCalendarUIManager.Instance.detailDescriptionTMP.text = __instance.storeEvent.newsDescription;
        }
    }
}
