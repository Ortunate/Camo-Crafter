using System;
using CsSkin.Core;

namespace CsSkin.Mod
{
    internal static partial class HandKit
    {
        private static int observedOpening = -1;
        private static bool recovering;
        private static bool retrySeries;
        private static int nextSeriesRetry;
        internal static void CheckOpening()
        {
            if (!HeatRuntime.Ready || !PlayerStore.HasInstance || !tickets.Open) { observedOpening = -1; return; }
            if (observedOpening != tickets.Day) Invite();
            else if (retrySeries && unchecked(Environment.TickCount-nextSeriesRetry)>=0) RecoverTicket();
        }
        internal static void RecoverTicket()
        {
            if (!HeatRuntime.Ready || !PlayerStore.HasInstance || recovering) return;
            recovering=true;
            try {
                if (tickets.Record.Length > 0)
                {
                    var ticket=WorkshopTicket.Read(tickets.Record);
                    ticket.Resume(tickets);
                    if(ticket.Step==TicketStep.Paid && DailyVisit.OnSlip(ticket.StartDay))FileReceipt(ticket);
                }
                StationPair.Current(tickets.Data)?.Resume(tickets,ref PlayerStore.Instance.playerCash);
                var series=StationSeries.Current(tickets.Data);
                retrySeries=series?.Step==SeriesStep.Booked && tickets.Open;
                if(retrySeries)
                {
                    nextSeriesRetry=unchecked(Environment.TickCount+2000);
                    series!.Resume(tickets,ref PlayerStore.Instance.playerCash);
                    retrySeries=series.Step==SeriesStep.Booked &&
                        tickets.Day>=(series.Done==series.Prints?series.Due:series.Day+series.Done);
                }
                else if(series?.Step==SeriesStep.Booked) series.Resume(tickets,ref PlayerStore.Instance.playerCash);
                DepotBatch.Current(tickets.Data)?.Resume(tickets,ref PlayerStore.Instance.playerCash);
                ResumeDisplay(false);
            }
            catch (Exception ex) { ModEntry.Warning("Workshop ticket recovery: " + ex.Message); }
            finally {recovering=false;}
        }
        internal static void SettleDepotAtSleep()
        {
            if(HeatRuntime.Ready && PlayerStore.HasInstance)
                DepotBatch.Current(tickets.Data)?.Resume(tickets,ref PlayerStore.Instance.playerCash,true);
        }
        internal static void Invite()
        {
            if (!HeatRuntime.Ready || !PlayerStore.HasInstance || !tickets.Open) return;
            observedOpening = tickets.Day;
            RecoverTicket();
            WorkshopOrderBook.RetryDelivery();
        }
    }
}
