using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CsSkin.Core
{
    public static class WorkshopRank
    {
        private const string Days = "cs_skin:professional_days";
        private const string Proof = "cs_skin:professional_quality";
        // Skilled saves already own their first three dates and their undated qualification flag.
        private const string Imported = "cs_skin:professional_history_v2";
        private const string QualityDays = "cs_skin:professional_quality_days";

        private static string[] Dates(Dictionary<string,string> data,string key) =>
            data.TryGetValue(key,out var saved) ? saved.Split(',') : Array.Empty<string>();
        private static void AddDate(Dictionary<string,string> data,string key,string date)
        {
            var dates=Dates(data,key);
            if(!dates.Contains(date))data[key]=string.Join(",",dates.Append(date));
        }
        public static int Count(Dictionary<string,string> data) => Math.Min(8,Dates(data,Days).Length);
        public static int QualityCount(Dictionary<string,string> data) =>
            Math.Min(2,Dates(data,Days).Intersect(Dates(data,QualityDays)).Count());
        public static bool Qualified(Dictionary<string,string> data) => data.ContainsKey(Proof);
        public static int Rate(Dictionary<string,string> data) => data.ContainsKey("cs_skin:master_v1") ? 5 :
            data.ContainsKey("cs_skin:skilled_v1") ? 8 : 12;

        public static void Paid(Dictionary<string,string> data,int day,int profit,bool quality)
        {
            if(Rate(data)==5)return;
            if(quality)data[Proof]="1";
            if(day>=0)
            {
                string date=day.ToString(CultureInfo.InvariantCulture);
                if(profit>0)AddDate(data,Days,date);
                if(quality)AddDate(data,QualityDays,date);
            }
            if(Qualified(data) && Count(data)>=3)data["cs_skin:skilled_v1"]="1";
            if(Count(data)>=8 && QualityCount(data)>=2)data["cs_skin:master_v1"]="1";
        }

        // Long-running contracts can re-enter settlement after midnight with their original cash proof.
        public static void Settled(Dictionary<string,string> data,string desk,string receipt,int day,int profit,bool quality)
        {
            if(Rate(data)==5)return;
            string key="cs_skin:rank_receipt/"+desk;
            if(data.TryGetValue(key,out var last) && last==receipt)return;
            Paid(data,day,profit,quality);
            data[key]=receipt;
        }

        public static void Import(IStationCounter shop,Func<int>? lastEnamelDay=null)
        {
            var data=shop.Data;
            if(data.ContainsKey(Imported))return;
            // Only paid orders enter the sample book. Self-owned historical cards omit the bare cost.
            foreach(var page in WorkshopSample.Pages(shop.SampleBook).Where(p=>p.OwnerSupplied))
            {
                bool palette=page.ReferenceDay==-3;
                var twice=palette?MeshPalette.Coat(page.State.Tint,2):WorkshopTicket.Treatment(page.State.KeepStripe,2);
                int passes=page.State.WearUnits==twice.WearUnits?2:1;
                // Historical palette cards omit the tariff. Credit only a margin positive even at the older quote.
                int minimumProfit=1;
                if(palette)
                {
                    var older=WorkshopTicket.PaletteTrial(page.Day,page.State.Tint);
                    older.QuoteNetwork(12);
                    minimumProfit=older.OperatingProfit(false,passes);
                }
                Paid(data,page.Day+passes-1,minimumProfit,true);
            }
            if(shop.Record.Length>0)
            {
                var ticket=WorkshopTicket.Read(shop.Record);
                if(ticket.Step==TicketStep.Paid)Paid(data,ticket.Due,ticket.OperatingProfit(ticket.Clip,ticket.Passes),ticket.Service);
            }
            if(data.TryGetValue("cs_skin:case/receipt",out var receipt))
            {
                var f=receipt.Split('|');
                if(f.Length==8 && int.TryParse(f[0],out int day) && int.TryParse(f[6],out int profit) &&
                    int.TryParse(f[3],out int gross) && gross>0)Paid(data,day,profit,true);
            }
            if(data.TryGetValue(CrewOrder.Key,out var raw))
            {
                var order=CrewOrder.Read(raw);
                if(order.Closed && !order.Declined && order.Gross>0)
                {
                    int pieces=order.Pieces.Split(new[]{','},StringSplitOptions.RemoveEmptyEntries).Length;
                    bool accepted=order.Prepared && order.Count>pieces;
                    int basis=0;
                    bool known=pieces==0 || data.TryGetValue("cs_skin:crew_bare_basis",out var saved) && int.TryParse(saved,out basis);
                    Paid(data,order.Arrived,known?order.Gross-order.Fee-order.Cost-basis:0,accepted);
                }
            }
            if(data.TryGetValue(StationPair.BookKey,out var spreads))
            {
                foreach(var pair in spreads.Split(new[]{';'},StringSplitOptions.RemoveEmptyEntries).Select(StationPair.Read))
                    if(pair.Step==PairStep.Paid)
                        Paid(data,pair.Due,pair.FeeBase-pair.NetworkFee-pair.Fee-pair.Marks*5/2-RegistrationJig.Rent,true);
            }
            var series=StationSeries.Current(data);
            if(series?.Step==SeriesStep.Paid)Paid(data,series.Due,series.Gross-series.NetworkFee-series.ResourceCost,true);
            var depot=DepotBatch.Current(data);
            if(depot?.Paid==true)Paid(data,depot.Due,depot.EstimatedProfit,true);
            // Old bench invoices carry no date. A matching merchant journal can still date the last sale.
            var batch=EnamelBatch.Read(shop);
            if(batch.Sold>0)Paid(data,lastEnamelDay?.Invoke()??-1,batch.Gross-EnamelBatch.Fee(batch.Gross,batch.InvoiceRate)-batch.InvoiceCost,true);
            data[Imported]="1";
        }
    }
}
