using System;
using System.Collections.Generic;
using System.Linq;

namespace CsSkin.Core
{
    public interface IDepotCounter : ISeriesCounter
    {
        int ChargedBooster(int required);
        bool SpendCharge(int id,int required,Action commit);
    }

    // The depot consigns its own blanks and teal, like the first supplied cutter.
    // The tag on the customer's saved sample defines both the preview and each finished piece.
    public sealed class DepotBatch
    {
        public const string Key="cs_skin:depot_batch_v1";
        public const int Pieces=3,Charge=45,DedicatedFee=90;
        private const string LastBoost="cs_skin:depot_last_boost_day";
        private int sharedShifts;
        public int SharedDays=>(sharedShifts&1)+((sharedShifts>>1)&1)+((sharedShifts>>2)&1);
        public int NetworkRate {get;private set;}
        public int NetPayment=>Payment-EnamelBatch.Fee(Payment,NetworkRate);
        // Signing consumes stored charge, with no cash debit. Use one credit per point for rank progress.
        public const int EnergyValuePerPoint=1;
        public int EstimatedProfit=>NetPayment-Charge*EnergyValuePerPoint;
        public int Payment=>Wallet-SharedDays*DedicatedFee;
        public int Day { get; }
        public int Booster { get; }
        public bool Contrast { get; }
        public StationPair Sample { get; }
        public int Done { get; private set; }
        public bool Paid { get; private set; }
        public int Due=>Day+2;
        public int Wallet=>Contrast?336:300;
        public string Booking=>"depot:"+Day.ToString(System.Globalization.CultureInfo.InvariantCulture);
        public bool Blocks(int day)=>!Paid || day<=Due;

        private DepotBatch(int day,int booster,bool contrast,StationPair sample)
        { Day=day;Booster=booster;Contrast=contrast;Sample=sample; }

        private string Encode()=>FormattableString.Invariant($"{Day}~{Booster}~{(Contrast?1:0)}~{Done}~{(Paid?1:0)}~{Sample.Encode()}~{sharedShifts}")+(NetworkRate==0?"":"~"+NetworkRate);
        public static DepotBatch? Current(Dictionary<string,string> data)
        {
            if(!data.TryGetValue(Key,out string row)) return null;
            var f=row.Split('~');
            if(f.Length!=7 && f.Length!=8) throw new FormatException("Invalid depot order.");
            return new DepotBatch(StationSeries.Number(f[0]),StationSeries.Number(f[1]),f[2]=="1",StationPair.Read(f[5]))
                {NetworkRate=f.Length==8?StationSeries.Number(f[7]):0,Done=StationSeries.Number(f[3]),Paid=f[4]=="1",sharedShifts=StationSeries.Number(f[6])};
        }
        public static bool Unlocked(Dictionary<string,string> data)=>StationSeries.HasRack(data) && StationSeries.Deliveries(data)>=2;
        public static bool HasContrastDate(int day)=>RegistrationJig.CycleEnd(day)/3%2==0;
        public static DepotBatch? Quote(IDepotCounter c,bool contrast,out string issue,int rate=0)
        {
            issue="depot_busy";
            if(!Unlocked(c.Data) || !WorkshopTicket.Available(c) || RegistrationJig.CycleEnd(c.Day)-c.Day!=2 ||
                !HandKitStock.Read(c.Tin,out var tin) || tin.LastDay>=c.Day) return null;
            var preset=RackPreset.Load(c.Data);
            if(preset==null) return null;
            var sample=StationPair.Read(preset.Sample);
            if(contrast)
            {
                issue="depot_no_contrast";
                if(!HasContrastDate(c.Day)) return null;
                var match=c.Data[StationPair.BookKey].Split(';').Select(StationPair.Read)
                    .FirstOrDefault(s=>s.Step==PairStep.Paid && WearCalculator.Tier(s.Left.WearUnits)!=WearCalculator.Tier(s.Right.WearUnits));
                if(match==null) return null;
                sample=match;
            }
            if(sample.Step!=PairStep.Paid) return null;
            int booster=c.ChargedBooster(Charge);
            issue=booster>0?"":"depot_charge";
            bool shared=c.Data.TryGetValue(LastBoost,out var last) && StationSeries.Number(last)==c.Day;
            return new DepotBatch(c.Day,booster,contrast,sample){sharedShifts=shared?1:0,NetworkRate=rate};
        }
        public bool Confirm(IDepotCounter c)
        {
            if(Quote(c,Contrast,out var issue,NetworkRate)?.Encode()!=Encode() || issue!="" || !HandKitStock.Read(c.Tin,out var tin)) return false;
            string booked=tin.RackBooking(Due,0),record=Encode();
            return c.SpendCharge(Booster,Charge,()=>{
                c.Data[RegistrationJig.StockKey]=booked;
                c.Data[Key]=record;
            });
        }
        public static void MarkNativeBoost(Dictionary<string,string> data,int day)
        {
            if(day<1)return;
            data[LastBoost]=day.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var o=Current(data);
            if(o==null || o.Paid || day<o.Day || day>o.Due)return;
            o.sharedShifts|=1<<(day-o.Day);
            data[Key]=o.Encode();
        }
        public void Resume(IDepotCounter c,ref int cash,bool goingToSleep=false)
        {
            if(Paid || c.Day<Day || !c.Open && !goingToSleep && c.Day<=Due ||
                !c.Data.TryGetValue(Key,out var row) || row!=Encode()) return;
            // All three charges and the client's entire material kit were loaded on signing.
            // Completed passes catch up after load. Only collection posts the single buyer wallet.
            Done=1+Math.Min(c.Day-Day,2);
            c.Data[Key]=Encode();
            if(Done!=Pieces || c.Day==Due && !goingToSleep ||
                !WorkshopReceipts.PaymentPosted(c.Data,Booking) && (long)cash+Payment>int.MaxValue) return;
            WorkshopReceipts.PostCash(c.Data,ref cash,Booking,false,NetPayment);
            WorkshopRank.Settled(c.Data,"depot",Booking,c.Day,EstimatedProfit,true);
            Paid=true;c.Data[Key]=Encode();
        }
    }
}
