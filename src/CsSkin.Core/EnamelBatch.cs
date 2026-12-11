using System;
using System.Globalization;

namespace CsSkin.Core
{
    // The four-mark deposit jar is shared with the stripping tray. Dry feed stays in the kit.
    public sealed class EnamelBatch
    {
        public const string Key="cs_skin:enamel_batch_v1",Product="workshop_teal_enamel";
        public const int PairCost=3,UpgradeCost=8,MarkBid=6;
        public int Pairs {get;private set;}
        public bool CoarseNext {get;private set;}
        public bool Metered {get;private set;}
        public int Basis {get;private set;}
        public int Sold {get;private set;}
        public int Gross=>Sold*MarkBid;
        public int InvoiceCost {get;private set;}
        public int Poured {get;private set;}
        public int PourCost {get;private set;}
        public int InvoiceRate {get;private set;}=12;
        public static int Fee(int gross,int rate=12)=>(int)(((long)gross*rate+50)/100);
        public string Encode()=>FormattableString.Invariant($"1/{Pairs}/{(CoarseNext?1:0)}/{(Metered?1:0)}/{Basis}/{Sold}/{InvoiceCost}/{Poured}/{PourCost}")+(InvoiceRate==12?"":"/"+InvoiceRate);
        public static EnamelBatch Read(IStationCounter c)
        {
            if(!c.Data.TryGetValue(Key,out var raw))return new EnamelBatch();
            var f=raw.Split('/');
            int N(int i)=>int.Parse(f[i],NumberStyles.None,CultureInfo.InvariantCulture);
            if((f.Length!=9 && f.Length!=10) || f[0]!="1" || N(1)>2 || N(2)>1 || N(3)>1 || N(5)>2*PaintDealer.JarCapacity || N(7)>PaintDealer.JarCapacity)
                throw new FormatException("Invalid enamel batch");
            return new EnamelBatch{Pairs=N(1),CoarseNext=N(2)==1,Metered=N(3)==1,Basis=N(4),Sold=N(5),InvoiceCost=N(6),Poured=N(7),PourCost=N(8),InvoiceRate=f.Length==10?N(9):12};
        }
        private void Save(IStationCounter c)=>c.Data[Key]=Encode();
        private const string TradeKey="cs_skin:enamel_paid_marks";
        public int TradeProgress(IStationCounter c)=>c.Data.TryGetValue(TradeKey,out var raw) && int.TryParse(raw,out int paid)?
            Math.Max(0,Math.Min(8,paid)):Sold;
        private void CreditTrade(IStationCounter c,int marks)=>c.Data[TradeKey]=Math.Min(8,TradeProgress(c)+marks).ToString(CultureInfo.InvariantCulture);
        public void Pack(IStationCounter c,PaintDealer jar)
        {
            if(!jar.Enamel || jar.Reclaim<=0)throw new InvalidOperationException("No qualified enamel to pack.");
            jar.DrawEnamel(c.Data,c.Day,jar.Reclaim,false);Basis=0;Save(c);
        }
        public bool Unpack(IStationCounter c,int marks,int cost)
        {
            var jar=PaintDealer.Read(c.Data);
            if(!jar.CanBottle(marks))return false;
            jar.Bottle(c.Data,marks);Basis+=cost;Save(c);return true;
        }
        public void RecordPackedSale(IStationCounter c,int marks,int cost,int rate=12)
        {
            InvoiceRate=rate;
            CreditTrade(c,marks);
            Sold=marks;InvoiceCost=cost;Save(c);
            WorkshopRank.Paid(c.Data,c.Day,Gross-Fee(Gross,rate)-cost,true);
        }
        public int BuySize(int available,int cash)=>Math.Max(0,Math.Min(2-Pairs,Math.Min(available,cash/PairCost)));
        public bool Buy(IStationCounter c,ref int cash,int pairs)
        {
            if(pairs<=0 || pairs>BuySize(pairs,cash))return false;
            cash-=pairs*PairCost;Pairs+=pairs;Save(c);return true;
        }
        public bool Install(IStationCounter c,ref int cash)
        {
            if(Metered || cash<UpgradeCost)return false;
            cash-=UpgradeCost;Metered=true;Save(c);return true;
        }
        // Each standard four-dose lot contains one coarse dose. The metering screen recovers it.
        public int Runs=>Math.Min(Pairs,Metered?2:1);
        public int Yield=>2*Runs-(Runs>0 && !Metered && CoarseNext?1:0);
        public int Binder=>Runs*(Metered?1:2);
        public bool CanMix(IStationCounter c,PaintDealer jar,out string booked)
        {
            booked="";
            return Runs>0 && c.Open && c.Cash>=Binder && jar.CanBottle(Yield) && !WorkshopTicket.HoldsDailyBench(c) &&
                HandKitStock.Read(c.Tin,out var tin) && tin.TryReserve(c.Day,1,0,out booked);
        }
        public bool Mix(IStationCounter c,ref int cash)
        {
            var jar=PaintDealer.Read(c.Data);
            if(!CanMix(c,jar,out string booked))return false;
            int runs=Runs,marks=Yield,cost=Binder;
            jar.Bottle(c.Data,marks);Basis+=runs*PairCost+cost;
            Pairs-=runs;if(runs%2!=0)CoarseNext=!CoarseNext;
            c.Tin=booked;cash-=cost;Save(c);return true;
        }
        public int SaleSize(IStationCounter c,PaintDealer jar,int wallet)=>jar.Enamel?
            Math.Min(Math.Min(jar.Reclaim,jar.Demand(c.Day)),Math.Max(0,wallet/MarkBid)):0;
        public int CostShare(int marks,int quantity)=>quantity==0?0:Basis*marks/quantity;
        public bool Sell(IStationCounter c,ref int cash,int marks,int wallet,int rate=12)
        {
            var jar=PaintDealer.Read(c.Data);
            if(marks<=0 || marks!=SaleSize(c,jar,wallet))return false;
            int gross=marks*MarkBid,net=gross-Fee(gross,rate);
            if((long)cash+net>int.MaxValue)return false;
            CreditTrade(c,marks);Sold=marks;InvoiceCost=CostShare(marks,jar.Reclaim);Basis-=InvoiceCost;
            jar.DrawEnamel(c.Data,c.Day,marks,true);cash+=net;InvoiceRate=rate;Save(c);
            WorkshopRank.Paid(c.Data,c.Day,net-InvoiceCost,true);return true;
        }
        public int PourSize(IStationCounter c,PaintDealer jar)=>jar.Enamel && HandKitStock.Read(c.Tin,out var tin)?
            Math.Min(jar.Reclaim,BoxCutterTreatment.TinCapacity-tin.Marks):0;
        public bool Pour(IStationCounter c)
        {
            var jar=PaintDealer.Read(c.Data);
            int marks=PourSize(c,jar);
            if(marks<=0 || !HandKitStock.Read(c.Tin,out var tin) || !tin.AdjustTeal(marks,out string next))return false;
            Poured=marks;PourCost=CostShare(marks,jar.Reclaim);Basis-=PourCost;
            jar.DrawEnamel(c.Data,c.Day,marks,false);c.Tin=next;Save(c);return true;
        }
    }
}
