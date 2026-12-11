using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CsSkin.Core
{
    public interface IStationCounter : ITicketCounter
    {
        bool Morning { get; }
        Dictionary<string,string> Data { get; }
        string? PairItem(int id,string sprite);
        int PairBareBid(int id,string sprite);
        void PrintPiece(int id,string sprite,ItemSkinState state);
        void DeliverPair(string key,int cutter,int mate);
    }

    public enum PairStep { Booked, Paid, Returned }

    public sealed class StationPair
    {
        public const string Mate="kitchen_knife", RecordKey="cs_skin:station_pair_v1", BookKey="cs_skin:station_spreads_v1";
        public int Day { get; }
        public int Due => Day+1;
        public int Cutter { get; }
        public int Knife { get; }
        public int CutterBasis { get; }
        public int KnifeBasis { get; }
        public bool MakeCutter { get; }
        public bool MakeKnife { get; }
        public ItemSkinState Left { get; }
        public ItemSkinState Right { get; }
        public PairStep Step { get; private set; }
        public int Sessions => (MakeCutter?1:0)+(MakeKnife?1:0);
        public int Fee => Sessions*RegistrationJig.Supplies;
        public int Marks => Sessions*BoxCutterTreatment.Dose;
        // 1 is a fresh brief. 2 carries a previously paid contrasting spread into the quote.
        private int tariff;
        public bool Daily => tariff!=0;
        public int Wallet => Daily ? CutterBasis+KnifeBasis+(tariff==2?89:71) : Math.Min(224,CutterBasis+KnifeBasis+Math.Min(44,CutterBasis/2)+Math.Min(44,KnifeBasis/2));
        public int Bonus => Daily ? Wallet-CutterBasis-KnifeBasis-53 : Math.Min(6,Wallet-CutterBasis-KnifeBasis);
        public int Tip => !Contrasts ? 0 : Daily ? (matchesSample ? 36 : 18) : Bonus;
        private bool matchesSample;
        private bool Contrasts => WearCalculator.Tier(Left.WearUnits)!=WearCalculator.Tier(Right.WearUnits);
        public int NetworkRate {get;private set;}
        public int FeeBase=>Gross-CutterBasis-KnifeBasis;
        public int NetworkFee=>EnamelBatch.Fee(FeeBase,NetworkRate);
        public int Gross => Wallet-Bonus+Tip;
        public string Key => FormattableString.Invariant($"station:{Day}:{Cutter}:{Knife}");
        public string[] ConfirmationLines(Func<string,object[],string> localize,int cutterEstimate,int knifeEstimate)
        {
            var lines=new[]
            {
                localize(Daily?"pair_daily_terms":"pair_terms",new object[]{Wallet,Wallet-Bonus,Tip,Gross,Due}),
                localize("pair_inputs",new object[]{Sessions,Marks,Fee,CutterBasis,KnifeBasis}),
                localize("pair_asis",new object[]{cutterEstimate,knifeEstimate,Sessions}),
                localize("pair_keep",new object[]{Cutter,Knife})
            };
            if(!Daily) return lines;
            int paint=Marks*5/2;
            int remainder=Gross-NetworkFee-cutterEstimate-knifeEstimate-paint-Fee;
            return lines.Concat(new[]{localize("pair_daily_margin",new object[]{cutterEstimate+knifeEstimate,paint,Fee,remainder,remainder-RegistrationJig.Rent})}).ToArray();
        }

        private StationPair(int day,int cutter,int knife,int cb,int kb,bool makeCutter,bool makeKnife,ItemSkinState left,ItemSkinState right)
        {
            if(day<0 || day>=int.MaxValue-2 || cutter<=0 || knife<=0 || cutter==knife ||
                cb<=0 || kb<=0 || (long)cb+kb>224 || !left.RegisterBars || !right.RegisterBars) throw new FormatException("Invalid station pair.");
            Day=day; Cutter=cutter; Knife=knife; CutterBasis=cb; KnifeBasis=kb;
            MakeCutter=makeCutter; MakeKnife=makeKnife; Left=left; Right=right;
        }
        public string Encode()=>Encode(Step);
        private string Encode(PairStep step)=>(Daily ? (tariff==1?"D1:":matchesSample?"D3:":"D2:") : "") + FormattableString.Invariant($"1/{(int)step}/{Day}/{Cutter}/{Knife}/{CutterBasis}/{KnifeBasis}/{(MakeCutter?1:0)}/{(MakeKnife?1:0)}/{Left.Encode()}/{Right.Encode()}")+(NetworkRate==0?"":"/"+NetworkRate);
        public static StationPair Read(string record)
        {
            int pricing=0;
            if(record.StartsWith("D",StringComparison.Ordinal))
            {
                if(record.Length<4 || record[2]!=':' || record[1]<'1' || record[1]>'3') throw new FormatException("Invalid collector quote.");
                pricing=record[1]-'0';
                record=record.Substring(3);
            }
            var f=record.Split('/');
            if((f.Length!=11 && f.Length!=12) || f[0]!="1") throw new FormatException("Unknown station order.");
            var n=f.Skip(1).Take(8).Select(s=>int.Parse(s,NumberStyles.None,CultureInfo.InvariantCulture)).ToArray();
            if(n[0]>2 || n[6]>1 || n[7]>1) throw new FormatException();
            return new StationPair(n[1],n[2],n[3],n[4],n[5],n[6]==1,n[7]==1,
                ItemSkinState.Decode(f[9])??throw new FormatException(),ItemSkinState.Decode(f[10])??throw new FormatException()){NetworkRate=f.Length==12?int.Parse(f[11],CultureInfo.InvariantCulture):0,Step=(PairStep)n[0],tariff=Math.Min(2,pricing),matchesSample=pricing==3};
        }
        public static StationPair? Current(Dictionary<string,string> data) =>
            data.TryGetValue(RecordKey,out string text) ? Read(text) : null;
        public bool Blocks(int day) => Step==PairStep.Booked || day<=RegistrationJig.CycleEnd(Day);
        private static bool Bare(string? raw)=>raw=="" || raw!=null && ItemSkinState.Decode(raw)?.SkinId=="";
        public static StationPair? Quote(IStationCounter c,int cutter,int knife,bool rubbed)
        {
            if(!WorkshopTicket.Available(c) || !RegistrationJig.Unlocked(c.SampleBook) || cutter<=0 || knife<=0 || cutter==knife) return null;
            string? a=c.PairItem(cutter,BoxCutterTreatment.SpriteName), b=c.PairItem(knife,Mate);
            var left=Bare(a)?RegistrationJig.Proof():ItemSkinState.Decode(a??"");
            var right=Bare(b)?ItemSkinState.RegisteredTeal(rubbed?3900:2000,BoxCutterTreatment.StarterSeed):ItemSkinState.Decode(b??"");
            if(left?.RegisterBars!=true || right?.RegisterBars!=true) return null;
            int cb=c.PairBareBid(cutter,BoxCutterTreatment.SpriteName),kb=c.PairBareBid(knife,Mate);
            if(cb<=0 || kb<=0 || (long)cb+kb>224) return null;
            return new StationPair(c.Day,cutter,knife,cb,kb,Bare(a),Bare(b),left,right);
        }
        public static StationPair? PublishedQuote(IStationCounter c,int cutter,int knife,bool rubbed,int networkRate=0)
        {
            var pair=Quote(c,cutter,knife,rubbed);
            if(pair==null || !WorkshopTicket.StoryAvailable(c)) return null;
            pair.NetworkRate=networkRate;pair.tariff=1;
            if(c.Data.TryGetValue(BookKey,out string pages))
            {
                foreach(var page in pages.Split(';').Select(Read))
                {
                    if(page.Step!=PairStep.Paid || page.Day>=c.Day || !page.Contrasts) continue;
                    pair.tariff=2;
                    if(page.Left.Encode()==pair.Left.Encode() && page.Right.Encode()==pair.Right.Encode())
                    { pair.matchesSample=true; break; }
                }
            }
            return pair;
        }
        public bool CanFund(IStationCounter c,out string tin)
        {
            tin=c.Tin;
            if(Sessions==0) return true;
            return RegistrationJig.Active(c.Data,Day,out _) && RegistrationJig.Active(c.Data,Day+Sessions-1,out _) &&
                c.Cash>=Fee && HandKitStock.Read(c.Tin,out var stock) && stock.TryReserve(Day,Sessions,Marks,out tin);
        }
        public bool Confirm(IStationCounter c,ref int cash)
        {
            if((Daily ? PublishedQuote(c,Cutter,Knife,Right.WearUnits==3900,NetworkRate) : Quote(c,Cutter,Knife,Right.WearUnits==3900))?.Encode()!=Encode() || !CanFund(c,out string tin) || cash<Fee) return false;
            if(c.Record!="") WorkshopTicket.Read(c.Record).Resume(c);
            if((c as IAttendedCounter)?.Visits?.Sign("pair",Day,Due,Gross,true)==false)return false;
            string record=Encode();
            // Reserve storage first. These existing entries and the cash field are posted on the shop thread.
            if(!c.Data.ContainsKey(RegistrationJig.StockKey)) c.Data.Add(RegistrationJig.StockKey,c.Tin);
            c.Data[RecordKey]=record;
            c.Data[RegistrationJig.StockKey]=tin;
            cash-=Fee;
            return true;
        }
        private bool Ready(IStationCounter c,int id,string sprite,ItemSkinState result,bool make)
        {
            string? raw=c.PairItem(id,sprite);
            if(raw==result.Encode()) return true;
            if(!make || !Bare(raw)) return false;
            c.PrintPiece(id,sprite,result);
            return c.PairItem(id,sprite)==result.Encode();
        }
        private void Save(IStationCounter c,PairStep step)
        { Step=step; c.Data[RecordKey]=Encode(); }
        public bool Withdraw(IStationCounter c)
        {
            if(Step!=PairStep.Booked || Current(c.Data)?.Encode()!=Encode() || WorkshopReceipts.Delivered(c.Data,Key)) return false;
            if(c.Day==Day && Sessions==2 && HandKitStock.Read(c.Tin,out var stock) && stock.LastDay==Due)
                c.Tin=stock.ReleaseLast(Due);
            Save(c,PairStep.Returned);
            (c as IAttendedCounter)?.Visits?.Close("pair",Day,false);
            return true;
        }
        public void Resume(IStationCounter c,ref int cash)
        {
            if(!c.Data.TryGetValue(RecordKey,out var record) || record!=Encode())return;
            var visits=(c as IAttendedCounter)?.Visits;
            if(Step!=PairStep.Booked){visits?.Close("pair",Day,Step==PairStep.Paid);return;}
            if(!WorkshopReceipts.Delivered(c.Data,Key))
            {
                if(c.Day>Due) { Save(c,PairStep.Returned);visits?.Close("pair",Day,false);return; }
                if(c.Day==Due && visits?.AtPickup("pair",Day)==false)return;
                if(c.Day<Day || !c.Open || !c.InventoryReady) return;
                if(!Ready(c,Cutter,BoxCutterTreatment.SpriteName,Left,MakeCutter)) return;
                if(MakeCutter && MakeKnife && c.Day<Due) return;
                if(!Ready(c,Knife,Mate,Right,MakeKnife) || c.Day!=Due || (long)cash+Gross>int.MaxValue) return;
                c.DeliverPair(Key,Cutter,Knife);
                if(!WorkshopReceipts.Delivered(c.Data,Key)) return;
            }
            // Receipt survives a save between physical collection, the one payment, and book archival.
            if(!WorkshopReceipts.PaymentPosted(c.Data,Key) && (long)cash+Gross>int.MaxValue) return;
            WorkshopReceipts.PostCash(c.Data,ref cash,Key,false,Gross-NetworkFee);
            WorkshopRank.Settled(c.Data,"pair",Key,c.Day,FeeBase-NetworkFee-Fee-Marks*5/2,true);
            string page=Encode(PairStep.Paid);
            c.Data.TryGetValue(BookKey,out string book);
            if(book==null || !book.Split(';').Contains(page)) c.Data[BookKey]=string.IsNullOrEmpty(book)?page:book+";"+page;
            Save(c,PairStep.Paid);
            visits?.Close("pair",Day,true);
        }
    }
}
