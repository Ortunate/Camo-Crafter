using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CsSkin.Core
{
    public interface ISeriesCounter : IStationCounter
    {
        IEnumerable<RackPiece> Shelf();
        bool PrintReserved(RackPiece piece,Action commit);
        void CollectSeries(StationSeries order);
    }

    public sealed class RackPiece
    {
        public int Id {get;}
        public string Sprite {get;}
        public int Estimate {get;}
        public string Before {get;}
        public string After {get;}
        public bool NeedsPrint=>Before!=After;
        public RackPiece(int id,string sprite,int estimate,string before,string after="")
        {Id=id;Sprite=sprite;Estimate=estimate;Before=before;After=after;}
        internal string Encode()=>FormattableString.Invariant($"{Id},{Sprite},{Estimate},{Before},{After}");
        internal static RackPiece Read(string row)
        {
            var f=row.Split(',');
            if(f.Length!=5) throw new FormatException("Invalid rack piece.");
            return new RackPiece(StationSeries.Number(f[0]),f[1],StationSeries.Number(f[2]),f[3],f[4]);
        }
    }

    public enum FeedRule { TinAndSupply, TinOnly, SupplyOnly }
    public sealed class RackPreset
    {
        public string Sample {get;}
        public int Count {get;}
        public int Ceiling {get;}
        public FeedRule Feed {get;}
        public RackPreset(string sample,int count=3,int ceiling=60,FeedRule feed=FeedRule.TinAndSupply)
        {
            if(count<1 || count>3 || ceiling<1 || ceiling>224 || (uint)feed>2) throw new ArgumentOutOfRangeException();
            Sample=sample;Count=count;Ceiling=ceiling;Feed=feed;
        }
        internal string Encode()=>FormattableString.Invariant($"{Count}~{Ceiling}~{(int)Feed}~{Sample}");
        public static RackPreset? Load(Dictionary<string,string> data)
        {
            if(!data.TryGetValue(StationPair.BookKey,out string pages)) return null;
            if(!data.TryGetValue(StationSeries.PresetKey,out string row)) return new RackPreset(pages.Split(';')[0]);
            var f=row.Split('~');
            if(f.Length!=4 || !pages.Split(';').Contains(f[3])) throw new FormatException("Unknown paid rack sample.");
            return new RackPreset(f[3],StationSeries.Number(f[0]),StationSeries.Number(f[1]),(FeedRule)StationSeries.Number(f[2]));
        }
    }

    public enum SeriesStep { Booked, Paid, Returned }
    public sealed class StationSeries
    {
        public const string Key="cs_skin:station_series_v1",PresetKey="cs_skin:rack_preset_v1";
        private const string Remainder="cs_skin:rack_teal_v1",Owned="cs_skin:rack_owned",Completed="cs_skin:series_count";
        public const int Rent=9,Purchase=45,MarkPrice=3;
        public int Day {get;private set;}
        public RackPiece[] Pieces {get;private set;}=Array.Empty<RackPiece>();
        public int Prints=>Pieces.Count(p=>p.NeedsPrint);
        public int Due=>Day+Math.Max(0,Prints-1);
        public int Done {get;private set;}
        public int ToolCost {get;private set;}
        public int FromTin {get;private set;}
        public int FromFeeder {get;private set;}
        public int Bought {get;private set;}
        public int Allowance {get;private set;}
        public bool Collector {get;private set;}
        public bool BuyRack {get;private set;}
        public SeriesStep Step {get;private set;}
        public int Wallet=>Pieces.Length*(224+Allowance);
        // A ready piece earns a sourcing fee. A new print also earns the buyer's production fee.
        public int Gross=>Pieces.Sum(p=>p.Estimate+(p.NeedsPrint?Allowance:Collector?44:24));
        public int FeeBase {get;private set;}
        public int NetworkRate {get;private set;}
        public int NetworkFee=>EnamelBatch.Fee(FeeBase,NetworkRate);
        public int ResourceCost=>Pieces.Sum(p=>p.Estimate)+Advance+(FromTin+FromFeeder)*MarkPrice;
        public int Advance=>ToolCost+Bought*MarkPrice+Prints*4;
        public string Booking=>FormattableString.Invariant($"series:{Day}");
        public bool Blocks(int day)=>Step==SeriesStep.Booked || day<=RegistrationJig.CycleEnd(Day);
        public bool Holds(int id)=>Step==SeriesStep.Booked && Pieces.Any(p=>p.Id==id);
        internal static int Number(string s)=>int.Parse(s,NumberStyles.None,CultureInfo.InvariantCulture);
        private static int Saved(Dictionary<string,string> data,string key)=>data.TryGetValue(key,out string n)?Number(n):0;
        public static int Deliveries(Dictionary<string,string> data)=>Saved(data,Completed);
        public static bool HasRack(Dictionary<string,string> data)=>data.ContainsKey(Owned);
        public static bool CollectorVisit(ISeriesCounter c)=>Deliveries(c.Data)>0 && RegistrationJig.CycleEnd(c.Day)/3%2==0;
        public static ItemSkinState Target(StationPair sample,string sprite,bool collector,int day)
        {
            var swatch=sprite==StationPair.Mate?sample.Right:sample.Left;
            if(!collector)return swatch;
            bool contrasting=RegistrationJig.CycleEnd(day)/3%4==0;
            return ItemSkinState.RegisteredTeal(contrasting && sprite==StationPair.Mate?3900:2000,swatch.Seed);
        }
        private string Encode()=>FormattableString.Invariant($"{Day}~{(int)Step}~{Done}~{ToolCost}~{FromTin}~{FromFeeder}~{Bought}~{Allowance}~{(Collector?1:0)}~{(BuyRack?1:0)}~")+string.Join(";",Pieces.Select(p=>p.Encode()))+(NetworkRate==0?"":FormattableString.Invariant($"~{NetworkRate}~{FeeBase}"));
        public static StationSeries? Current(Dictionary<string,string> data)
        {
            if(!data.TryGetValue(Key,out string row)) return null;
            var f=row.Split('~');
            if(f.Length!=11 && f.Length!=13) throw new FormatException("Invalid station series.");
            return new StationSeries{NetworkRate=f.Length==13?Number(f[11]):0,FeeBase=f.Length==13?Number(f[12]):0,Day=Number(f[0]),Step=(SeriesStep)Number(f[1]),Done=Number(f[2]),ToolCost=Number(f[3]),
                FromTin=Number(f[4]),FromFeeder=Number(f[5]),Bought=Number(f[6]),Allowance=Number(f[7]),Collector=f[8]=="1",
                BuyRack=f[9]=="1",Pieces=f[10].Split(';').Select(RackPiece.Read).ToArray()};
        }
        private static bool Compatible(RackPiece p,ItemSkinState target,out string result)
        {
            result=target.Encode();
            if(p.Before=="" || ItemSkinState.Decode(p.Before)?.SkinId=="") return true;
            var prior=ItemSkinState.Decode(p.Before);
            if(prior?.RegisterBars!=true || Math.Abs(prior.WearUnits-target.WearUnits)>200) return false;
            result=p.Before;return true;
        }
        private const string DemandKey="cs_skin:station_deliveries_v2";
        public const int Capacity=8, DemandDays=18;
        // Code before v2 retained only the latest paid receipt.
        private static IEnumerable<(int day,int count)> Recent(Dictionary<string,string> data,int day)
        {
            if(data.TryGetValue(DemandKey,out string rows))
            {
                foreach(string row in rows.Split(new[]{';'},StringSplitOptions.RemoveEmptyEntries))
                {
                    var fields=row.Split(',');
                    int issued=Number(fields[0]);
                    if((long)issued+DemandDays>day) yield return (issued,Number(fields[1]));
                }
            }
            else if(Current(data) is StationSeries last && last.Step==SeriesStep.Paid && (long)last.Day+DemandDays>day)
                yield return (last.Day,last.Pieces.Length);
        }
        public static int Remaining(Dictionary<string,string> data,int day)=>Math.Max(0,Capacity-Recent(data,day).Sum(v=>v.count));
        public static int SupplyDay(Dictionary<string,string> data,int day,int required)
        {
            foreach(var receipt in Recent(data,day).OrderBy(v=>v.day))
            {
                int next=(int)Math.Min(int.MaxValue,(long)receipt.day+DemandDays);
                if(Remaining(data,next)>=required)return next;
            }
            return day;
        }
        private static string DemandHistory(Dictionary<string,string> data,int day)=>
            string.Join(";",Recent(data,day).Select(v=>FormattableString.Invariant($"{v.day},{v.count}")));

        public static IEnumerable<RackPiece> Candidates(ISeriesCounter c,RackPreset preset,bool collector)
        {
            var sample=StationPair.Read(preset.Sample);
            foreach(var p in c.Shelf().OrderBy(p=>p.Estimate).ThenBy(p=>p.Id))
            {
                if(p.Id<=0 || p.Estimate<=0 || p.Estimate>preset.Ceiling ||
                    p.Sprite!=BoxCutterTreatment.SpriteName && p.Sprite!=StationPair.Mate)continue;
                if(Compatible(p,Target(sample,p.Sprite,collector,c.Day),out string after))
                    yield return new RackPiece(p.Id,p.Sprite,p.Estimate,p.Before,after);
            }
        }
        public static StationSeries? Quote(ISeriesCounter c,RackPreset preset,bool collector,bool buy,int skip,out string issue)
            =>Quote(c,preset,collector,buy,skip,out issue,null);
        public static StationSeries? Quote(ISeriesCounter c,RackPreset preset,bool collector,bool buy,int skip,out string issue,int[]? exact,int rate=0)
        {
            issue="series_busy";
            if(!WorkshopTicket.Available(c) || !c.Data.TryGetValue(StationPair.BookKey,out string pages) ||
                !pages.Split(';').Contains(preset.Sample) || collector && !CollectorVisit(c)) return null;
            var sample=StationPair.Read(preset.Sample);
            if(sample.Step!=PairStep.Paid || !HandKitStock.Read(c.Tin,out var tin)) return null;
            int sales=Deliveries(c.Data);
            var order=new StationSeries{Day=c.Day,Collector=collector,BuyRack=buy && !HasRack(c.Data),
                Allowance=collector?106:sales>=2?104:58};
            order.ToolCost=HasRack(c.Data)?0:buy?Purchase:c.Data.ContainsKey(Key)?Rent:0;
            int remaining=Remaining(c.Data,c.Day);
            if(remaining<(collector?2:1)){issue="series_demand";return order;}
            int count=collector?2:Math.Min(preset.Count,remaining);
            var choices=new List<RackPiece>();
            var eligible=Candidates(c,preset,collector);
            if(exact!=null)
            {
                if(exact.Length!=count || exact.Distinct().Count()!=count){issue="series_stale";return order;}
                var shelf=eligible.ToDictionary(p=>p.Id);
                foreach(int id in exact)
                {
                    if(!shelf.TryGetValue(id,out var piece) || collector && choices.Any(p=>p.Sprite==piece.Sprite))
                    {issue="series_stale";return order;}
                    choices.Add(piece);
                }
            }
            else foreach(var p in eligible)
            {
                if(p.Id==skip || collector && choices.Any(x=>x.Sprite==p.Sprite))continue;
                choices.Add(p);
                if(choices.Count==count) break;
            }
            order.Pieces=choices.ToArray();
            if(choices.Count<count) {issue="series_stock";return order;}
            // Only the first four stock places carry the full production fee. Within a
            // mixed lot, allocate those places to new prints before sourcing ready pieces.
            if(sales>=2 && order.Prints>0)
            {
                int full=Math.Min(order.Prints,Math.Max(0,remaining-4));
                order.Allowance=(full*order.Allowance+(order.Prints-full)*36)/order.Prints;
            }
            if(order.Due>RegistrationJig.CycleEnd(c.Day) || order.Prints>0 && tin.LastDay>=c.Day){issue="series_schedule";return order;}
            order.NetworkRate=rate;
            if(rate!=0)order.FeeBase=order.Pieces.Sum(p=>Math.Max(0,p.Estimate+(p.NeedsPrint?order.Allowance:collector?44:24)-Math.Max(0,c.PairBareBid(p.Id,p.Sprite))));
            int need=order.Prints*4;
            order.FromFeeder=Math.Min(need,Saved(c.Data,Remainder));
            order.FromTin=preset.Feed==FeedRule.SupplyOnly?0:Math.Min(need-order.FromFeeder,tin.Marks);
            int shortfall=need-order.FromTin-order.FromFeeder;
            if(shortfall>0 && preset.Feed==FeedRule.TinOnly){issue="series_paint";return order;}
            order.Bought=shortfall;
            if(c.Cash<order.Advance){issue="series_cash";return order;}
            issue="";return order;
        }
        public bool Confirm(ISeriesCounter c,RackPreset preset,int skip,ref int cash)
            =>Confirm(c,preset,skip,ref cash,null);
        public bool Confirm(ISeriesCounter c,RackPreset preset,int skip,ref int cash,int[]? exact)
        {
            var fresh=Quote(c,preset,Collector,BuyRack,skip,out string issue,exact,NetworkRate);
            if(issue!="" || fresh?.Encode()!=Encode() || cash<Advance || !HandKitStock.Read(c.Tin,out var tin)) return false;
            string record=Encode(),rule=preset.Encode();
            string next=Prints==0?c.Tin:tin.RackBooking(Due,FromTin);
            int rest=Saved(c.Data,Remainder)-FromFeeder;
            c.Data[DemandKey]=DemandHistory(c.Data,Day);
            c.Data[Key]=record;c.Data[PresetKey]=rule;c.Data[RegistrationJig.StockKey]=next;
            c.Data[Remainder]=rest.ToString(CultureInfo.InvariantCulture);
            if(BuyRack)c.Data[Owned]="1";
            cash-=Advance;
            return true;
        }
        public void Resume(ISeriesCounter c,ref int cash)
        {
            if(Step!=SeriesStep.Booked || !c.Data.TryGetValue(Key,out string row) || row!=Encode() || c.Day<Day) return;
            if(!c.Delivered(Booking))
            {
                if(c.Day>Due){Withdraw(c,ref cash);return;}
                if(!c.Open || !c.InventoryReady) return;
                if(Done<Prints)
                {
                    if(c.Day<Day+Done) return;
                    if(c.Day>Day+Done){Withdraw(c,ref cash);return;}
                    var piece=Pieces.Where(p=>p.NeedsPrint).ElementAt(Done);
                    if(!c.PrintReserved(piece,()=>{Done++;c.Data[Key]=Encode();})) return;
                }
                if(Done!=Prints || c.Day!=Due || (long)cash+Gross>int.MaxValue) return;
                c.CollectSeries(this);
                if(!c.Delivered(Booking)) return;
            }
            if(!WorkshopReceipts.PaymentPosted(c.Data,Booking) && (long)cash+Gross>int.MaxValue)return;
            WorkshopReceipts.PostCash(c.Data,ref cash,Booking,false,Gross-NetworkFee);
            WorkshopRank.Settled(c.Data,"series",Booking,c.Day,Gross-NetworkFee-ResourceCost,true);
            string history=DemandHistory(c.Data,Day);
            c.Data[DemandKey]=history+(history.Length==0?"":";")+FormattableString.Invariant($"{Day},{Pieces.Length}");
            Step=SeriesStep.Paid;
            string final=Encode(),sales=(Deliveries(c.Data)+1).ToString(CultureInfo.InvariantCulture);
            c.Data[Completed]=sales;c.Data[Key]=final;
        }
        public bool Withdraw(ISeriesCounter c,ref int cash)
        {
            if(Step!=SeriesStep.Booked || !c.Data.TryGetValue(Key,out string row) || row!=Encode() || c.Delivered(Booking))return false;
            int unused=Prints-Done;
            if((long)cash+unused*4>int.MaxValue || !HandKitStock.Read(c.Tin,out var tin))return false;
            int rest=Saved(c.Data,Remainder)+unused*4;
            string next=Prints>0 && tin.LastDay==Due?tin.RackBooking(Math.Max(0,Day+Done-1),0):c.Tin;
            Step=SeriesStep.Returned;
            c.Data[Key]=Encode();c.Data[Remainder]=rest.ToString(CultureInfo.InvariantCulture);
            c.Data[RegistrationJig.StockKey]=next;cash+=unused*4;
            return true;
        }
    }
}
