using System;
using System.Collections.Generic;
using CsSkin.Core;

namespace CsSkin.Mod
{
    internal static partial class HandKit
    {
        private static readonly Dictionary<int,PaperSurface> businessPages=new Dictionary<int,PaperSurface>();
        private static CustomUIBuilder BeginBusiness(int number,string title,string identity,string balance,
            string specimen,ItemSkinState? coating=null,string? atlas=null)
        {
            // The legacy launcher hands off to a desk. Physical papers and native windows have separate owners.
            if(!passiveRefresh && window!=null && window.IsAlive)Close();
            if(!businessPages.TryGetValue(number,out var surface))
            {
                surface=new PaperSurface("cs_skin.business_"+number,number%2==0?86:-82);
                businessPages.Add(number,surface);
            }
            var b=surface.Open(title,600,434,number==23 || number==25 || number==29 || number==31);
            b.AddLabel(identity,"identity").AddLabel(balance,"balance").AddLabel(L("desk_date",tickets.Day),"date");
            BusinessSpecimen(b,surface.Pins,specimen,coating,atlas);
            if(number==29)
            {
                BeginWholesaleRows(ref b);
                surface.Builder=b;
            }
            else b.BeginScroll(252);
            return b;
        }
        static partial void BusinessSpecimen(CustomUIBuilder b,List<string> retained,string specimen,ItemSkinState? coating,string? atlas);
        static partial void ArrangeBusiness(CustomUIBuilder b,int number);
        static partial void BeginWholesaleRows(ref CustomUIBuilder b);
        internal static float WholesaleScrollPosition(float saved,float current,float? previousTop,float? newTop,float range)
        {
            float target=previousTop.HasValue && newTop.HasValue?current+newTop.Value-previousTop.Value:saved;
            return Math.Max(0,Math.Min(target,range));
        }
        private static void ShowBusiness(this CustomUIBuilder b,int number)
        {
            if(number!=29)b.End();
            ArrangeBusiness(b,number);
            if(!passiveRefresh)b.Show();
        }
        private static bool HasBusinessProof(int n)=>businessPages.TryGetValue(n,out var surface) && surface.Pins.Count>0;
        private static List<string>? PagePins(CustomUIBuilder b)
        {
            foreach(var page in businessPages.Values)if(page.Handle==b.Handle)return page.Pins;
            return null;
        }
        private static CustomUIWindow? BusinessWindow(int n)=>businessPages.TryGetValue(n,out var page)?page.Handle:null;
        private static string ShopCash()=>L("sheet_cash",tickets.Cash);

        private static int stockRevision,deskRevision;
        internal static void CaseStockChanged()=>stockRevision++;
        private static (int day,int cash,PlayerStore.StoreState state,StoreClient? guest,int wallet,int stock,
            string tin,string? enamel,string? jar,string record,StoreClient? counterGuest,bool sack) lastDeskState;
        private static int DeskRevision()
        {
            var guest=PlayerStore.Instance.currentClientInstance?.GetClientBlueprint();
            // The native queue exposes the blueprint before its arrival callback makes stock available.
            var counterGuest=WorkshopVisitors.CounterGuest;
            tickets.Data.TryGetValue(EnamelBatch.Key,out var enamel);
            tickets.Data.TryGetValue(PaintDealer.Key,out var jar);
            var now=(tickets.Day,tickets.Cash,PlayerStore.Instance.storeState,guest,guest?.GetBudget()??0,
                stockRevision,tickets.Tin,enamel,jar,tickets.Record,counterGuest,WorkshopVisitors.HasSack(counterGuest));
            if(!lastDeskState.Equals(now)){lastDeskState=now;deskRevision++;}
            return deskRevision;
        }
        private static long nextPhysicalCheck;
        internal static void RefreshBusinessDesks(bool frame=false)
        {
            if(!PlayerStore.HasInstance || !HeatRuntime.Ready || passiveRefresh)return;
            businessPages.TryGetValue(23,out var dealer);
            businessPages.TryGetValue(24,out var stripper);
            businessPages.TryGetValue(25,out var enamel);
            businessPages.TryGetValue(29,out var dispatch);
            businessPages.TryGetValue(31,out var terms);
            bool hasProduction=enamel?.Refresh!=null || dispatch?.Refresh!=null || terms?.Refresh!=null || caseLabel.Refresh!=null;
            bool watchShelf=workshopBench.WatchesShelf || treatment.WatchesShelf || stripper?.WatchesShelf==true || dealer?.WatchesShelf==true;
            if(!watchShelf && !hasProduction && dealer?.Refresh==null && purchase.Refresh==null && attendance.Refresh==null && appointments.Refresh==null)return;
            bool forecastVisible=attendance.Refresh!=null && attendance.Handle?.IsVisible==true;
            bool caseVisible=caseLabel.Revision!=null && caseLabel.Handle?.IsVisible==true;
            bool physical=forecastVisible || caseVisible || watchShelf;
            if(frame && physical)
            {
                long now=System.Diagnostics.Stopwatch.GetTimestamp();
                physical=now>=nextPhysicalCheck;
                if(physical)nextPhysicalCheck=now+System.Diagnostics.Stopwatch.Frequency/5;
            }
            passiveRefresh=true;
            try
            {
                if(hasProduction)
                {
                    int revision=DeskRevision();
                    enamel?.UpdateIfChanged(revision);dispatch?.UpdateIfChanged(revision);
                    if(physical && caseVisible)caseLabel.UpdateIfChanged(caseLabel.Revision!());
                    terms?.UpdateIfChanged(revision);
                }
                if(dealer?.Refresh!=null)dealer.UpdateIfChanged(DealerRevision());
                if(physical && watchShelf && EmporiumEntry.Instance!=null)
                {
                    // All visible papers share one ownership scan on the existing
                    // five-Hz inventory clock. Commits still check synchronously.
                    bool owned=ArtisanOpen && WorkshopOrderBook.HasOwnedKit;
                    if(workshopBench.WatchesShelf)workshopBench.CheckShelf!(owned);
                    if(treatment.WatchesShelf)treatment.CheckShelf!(owned);
                    if(dealer?.WatchesShelf==true)dealer.CheckShelf!(owned);
                    if(stripper?.WatchesShelf==true)stripper.CheckShelf!(owned);
                }
                if(appointments.Refresh!=null)appointments.UpdateIfChanged(AgendaRevision());
                if(purchase.Refresh!=null)purchase.UpdateIfChanged(CrewRevision());
                if(physical && forecastVisible)attendance.UpdateIfChanged(ForecastRevision());
            }
            finally{passiveRefresh=false;}
        }
        private static (int desk,(int,int,int,string) stock) lastDealerState;
        private static int dealerRevision;
        private static int DealerRevision()
        {
            var now=(DeskRevision(),WorkshopVisitors.CounterStock);
            if(!now.Equals(lastDealerState)){lastDealerState=now;dealerRevision++;}
            return dealerRevision;
        }
        private static (int desk,int visits,bool sign,decimal goods,long loose,int grades,int concentrate,int marks,bool line) lastForecast;
        private static int forecastRevision;
        private static int ForecastRevision()
        {
            var display=CoatingDisplay.Read();
            var now=(DeskRevision(),WorkshopVisitors.AttendanceRevision,display.Sign,display.Attached,
                display.Loose,display.CaseGrades,display.ConcentrateTins,display.GradedMarks,StandingLine.OrderSize(display)>0);
            if(!now.Equals(lastForecast)){lastForecast=now;forecastRevision++;}
            return forecastRevision;
        }
        private static (int desk,int attendance,bool present,bool licensed,string samples,string? pair,string? series,
            string? depot,string? crew,string? display,string? referral,int entries) lastAgendaState;
        private static int agendaRevision;
        private static int AgendaRevision()
        {
            var data=tickets.Data;
            string? Read(string key)=>data.TryGetValue(key,out var raw)?raw:null;
            var guest=PlayerStore.Instance.currentClientInstance?.GetClientBlueprint();
            var now=(DeskRevision(),WorkshopVisitors.AttendanceRevision,WorkshopVisitors.PresentCollector(guest),
                ArtisanOpen,tickets.SampleBook,Read(StationPair.RecordKey),Read(StationSeries.Key),Read(DepotBatch.Key),
                Read(CrewOrder.Key),Read(ShopWindow.StockKey),Read(ShopWindow.SampleKey),data.Count);
            if(!lastAgendaState.Equals(now)){lastAgendaState=now;agendaRevision++;}
            return agendaRevision;
        }
        private static (int day,StoreClient? guest,int wallet,bool present,bool daily,bool free,string? order) lastCrewState;
        private static int crewRevision;
        private static int CrewRevision()
        {
            var guest=PlayerStore.Instance.currentClientInstance?.GetClientBlueprint();
            tickets.Data.TryGetValue(CrewOrder.Key,out var order);
            var now=(tickets.Day,guest,guest?.GetBudget()??0,CrewDesk.AtCounter,DailyVisit.UsingCollector,CrewDesk.FreeTomorrow(),order);
            if(!lastCrewState.Equals(now)){lastCrewState=now;crewRevision++;}
            return crewRevision;
        }
    }
}

