using System;
using System.Collections.Generic;
using System.Globalization;

namespace CsSkin.Core
{
    // The workshop tin contains graded paint. Reclaim stays separate until sold or refined.
    public sealed class PaintDealer
    {
        public const string Key="cs_skin:paint_dealer_v1";
        public const int JarCapacity=4, Deposit=2, TrayFee=4, Ask=10, Bid=8;
        public int BoughtThrough { get; private set; }
        public int DemandThrough { get; private set; }
        public int Sold { get; private set; }
        public bool Jar { get; private set; }
        public int Reclaim { get; private set; }
        public string Finish { get; private set; }="";
        public int Impurity { get; private set; }
        public bool Enamel=>Finish==EnamelBatch.Product;
        internal bool CanBottle(int marks)=>Jar && marks>0 && Reclaim+marks<=JarCapacity && (Reclaim==0 || Enamel);
        internal void Bottle(Dictionary<string,string> data,int marks)
        {
            Reclaim+=marks;Finish=EnamelBatch.Product;Impurity=0;Save(data);
        }
        internal void DrawEnamel(Dictionary<string,string> data,int day,int marks,bool sold)
        {
            if(sold){Sold=(day>DemandThrough?0:Sold)+marks;DemandThrough=RegistrationJig.CycleEnd(day);}
            Reclaim-=marks;ClearEmpty();Save(data);
        }
        public void UseLooseDemand(Dictionary<string,string> data,int day,int marks)
        {
            if(marks<0 || marks>Demand(day))throw new ArgumentOutOfRangeException(nameof(marks));
            Sold=4-Demand(day)+marks;DemandThrough=RegistrationJig.CycleEnd(day);Save(data);
        }
        private string Encode()=>FormattableString.Invariant($"{BoughtThrough}/{DemandThrough}/{Sold}/{(Jar?1:0)}/{Reclaim}/{Finish}/{Impurity}");
        public static PaintDealer Read(Dictionary<string,string> data)
        {
            if(!data.TryGetValue(Key,out string raw)) return new PaintDealer();
            var f=raw.Split('/');
            int n(int i)=>int.Parse(f[i],NumberStyles.None,CultureInfo.InvariantCulture);
            if(f.Length!=7 || (f[3]!="1" && f[3]!="0")) throw new FormatException("Invalid dealer record.");
            var d=new PaintDealer{BoughtThrough=n(0),DemandThrough=n(1),Sold=n(2),Jar=f[3]=="1",Reclaim=n(4),Finish=f[5],Impurity=n(6)};
            if(d.Reclaim>JarCapacity || d.Sold>4 || d.Impurity>10000 || (d.Reclaim==0)!=(d.Finish=="") ||
                d.Reclaim>0 && !d.Jar) throw new FormatException("Invalid reclaim jar.");
            return d;
        }
        public int Demand(int day)=>day>DemandThrough?4:4-Sold;
        private static string Pigment(ItemSkinState state)=>state.Tint==MeshTint.Dark?"palette_dark":
            state.Tint==MeshTint.Light?"palette_light":state.SkinId;
        public bool Fits(ItemSkinState state,int yield)=>Jar && Reclaim+yield<=JarCapacity &&
            (Reclaim==0 || Finish==Pigment(state));
        private void ClearEmpty(){if(Reclaim==0){Finish=""; Impurity=0;}}
        private void Save(Dictionary<string,string> data)=>data[Key]=Encode();
        public bool CanTrade(Dictionary<string,string> data,int cash,int day,PaintTrade action)=>Trade(data,ref cash,day,action,false);
        public bool Trade(Dictionary<string,string> data,ref int cash,int day,PaintTrade action)=>Trade(data,ref cash,day,action,true);
        private bool Trade(Dictionary<string,string> data,ref int cash,int day,PaintTrade action,bool commit)
        {
            if(day<1 || Read(data).Encode()!=Encode()) return false;
            data.TryGetValue(RegistrationJig.StockKey,out string raw);
            if(!HandKitStock.Read(raw??"",out var tin)) return false;
            int delta=0,teal=0,reclaim=0,sold=0;
            switch(action)
            {
                case PaintTrade.Buy: if(day<=BoughtThrough || cash<Ask) return false; delta=-Ask;teal=4;break;
                case PaintTrade.BuyBlend: if(day<=BoughtThrough || cash<12) return false;delta=-12;break;
                case PaintTrade.Sell: if(Demand(day)<4) return false;delta=Bid;teal=-4;sold=4;break;
                case PaintTrade.BorrowJar: if(Jar || cash<Deposit) return false;delta=-Deposit;break;
                case PaintTrade.ReturnJar: if(!Jar || Reclaim!=0) return false;delta=Deposit;break;
                case PaintTrade.SellReclaim:
                    if(Enamel)return false;
                    sold=Math.Min(Demand(day),Reclaim);
                    if(sold<=0) return false;
                    reclaim=-sold;delta=sold*2;break;
                case PaintTrade.Refine:
                    if(Reclaim<2 || Finish!=BoxCutterTreatment.Finish) return false;
                    reclaim=-2;teal=1;break;
                default: return false;
            }
            string next=raw??"";
            if((long)cash+delta>int.MaxValue || teal!=0 && !tin.AdjustTeal(teal,out next)) return false;
            if(action==PaintTrade.BuyBlend && !tin.RestockBlend(out next)) return false;
            if(!commit) return true;
            if(action==PaintTrade.Buy || action==PaintTrade.BuyBlend) BoughtThrough=RegistrationJig.CycleEnd(day);
            if(sold>0){Sold=(day>DemandThrough?0:Sold)+sold;DemandThrough=RegistrationJig.CycleEnd(day);}
            if(action==PaintTrade.BorrowJar || action==PaintTrade.ReturnJar) Jar=action==PaintTrade.BorrowJar;
            Reclaim+=reclaim;ClearEmpty();
            Save(data);
            if(teal!=0 || action==PaintTrade.BuyBlend) data[RegistrationJig.StockKey]=next;
            cash+=delta;
            return true;
        }
        public static int Maximum(string sprite)=>sprite=="crowbar" || sprite=="pipe"?4:
            sprite==BoxCutterTreatment.SpriteName || sprite==StationPair.Mate || sprite==MeshPalette.Sprite?2:0;
        public bool Strip(Dictionary<string,string> data,ref int cash,int day,int id,string sprite,string tag,bool discard,Action<string> setTag,out int recovered)
        {
            recovered=0;
            var state=ItemSkinState.Decode(tag);
            int maximum=Maximum(sprite);
            data.TryGetValue(RegistrationJig.StockKey,out string raw);
            if(state==null || SkinCatalog.Find(state.SkinId)==null || id<=0 || day<1 || maximum==0 ||
                cash<TrayFee || Read(data).Encode()!=Encode() || (!discard && !Fits(state,maximum)) ||
                !HandKitStock.Read(raw??"",out var stock) || !stock.TryReserve(day,1,0,out string booked)) return false;
            var rng=new RandomStream(unchecked(state.Seed+(uint)id*2654435761u));
            if(!discard && rng.Below(4)!=0) recovered=maximum;
            if(recovered>0)
            {
                Impurity=(Impurity*Reclaim+state.WearUnits*recovered)/(Reclaim+recovered);
                Finish=Pigment(state); Reclaim+=recovered;
            }
            string dealer=Encode();
            // All strings exist before the plain native tag field and the save fields change.
            setTag("1||0|0");
            data[Key]=dealer;
            data[RegistrationJig.StockKey]=booked;
            cash-=TrayFee;
            return true;
        }
    }

    public enum PaintTrade { Buy, Sell, BorrowJar, ReturnJar, SellReclaim, Refine, BuyBlend }
}
