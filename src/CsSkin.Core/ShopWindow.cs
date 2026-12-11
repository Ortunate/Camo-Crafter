using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CsSkin.Core
{
    public enum WindowStep { Display, Floor, Premium, Paid, Released }

    public sealed class ShopWindow
    {
        public const string StockKey="cs_skin:display_stock_v1", SampleKey="cs_skin:display_card_v1";
        public int Day {get;private set;}
        public int Id {get;private set;}
        public string Sprite {get;private set;}="";
        public string Tag {get;private set;}="";
        public int NetworkRate {get;private set;}
        public int BareBasis {get;private set;}
        public int NetworkFee=>EnamelBatch.Fee(Math.Max(0,Price-BareBasis),NetworkRate);
        public int Estimate {get;private set;}
        public WindowStep Step {get;private set;}
        public bool High {get;private set;}
        public int Floor=>Estimate+4;
        public int Budget=>Floor+Math.Min(28,Estimate/3);
        public int Price=>High?Budget:Floor;
        public string Order=>FormattableString.Invariant($"window:{Day}:{Id}");
        public bool Holds=>Step==WindowStep.Display || Step==WindowStep.Floor || Step==WindowStep.Premium;
        public bool Blocks(int day)=>Holds || day<=RegistrationJig.CycleEnd(Day);
        public string Encode()=>FormattableString.Invariant($"{Day}/{Id}/{Sprite}/{Tag}/{Estimate}/{(int)Step}/{(High?1:0)}")+(NetworkRate==0?"":FormattableString.Invariant($"/{NetworkRate}/{BareBasis}"));
        public static ShopWindow? Current(Dictionary<string,string> data)
        {
            if(!data.TryGetValue(StockKey,out string raw)) return null;
            var f=raw.Split('/');
            int n(int i)=>int.Parse(f[i],NumberStyles.None,CultureInfo.InvariantCulture);
            if((f.Length!=7 && f.Length!=9) || n(5)>4 || n(6)>1) throw new FormatException("Invalid window receipt.");
            var w=new ShopWindow{NetworkRate=f.Length==9?n(7):0,BareBasis=f.Length==9?n(8):0,Day=n(0),Id=n(1),Sprite=f[2],Tag=f[3],Estimate=n(4),Step=(WindowStep)n(5),High=f[6]=="1"};
            if(!Valid(w.Day,w.Id,w.Sprite,w.Tag,w.Estimate)) throw new FormatException("Invalid display item.");
            return w;
        }
        private static bool Valid(int day,int id,string sprite,string tag,int estimate)=>day>0 && day<int.MaxValue-3 && id>0 &&
            PaintDealer.Maximum(sprite)>0 && SkinCatalog.Find(ItemSkinState.Decode(tag)?.SkinId??"")!=null && estimate>0 && estimate<=224;
        public static ShopWindow? Quote(IStationCounter c,int id,string sprite,int estimate,int rate=0)
        {
            string tag=c.PairItem(id,sprite)??"";
            return (c.Open || c.Morning) && Valid(c.Day,id,sprite,tag,estimate) && WorkshopTicket.BookingFree(c) && !PinnedThisCycle(c.Data,c.Day)?
                new ShopWindow{NetworkRate=rate,BareBasis=rate==0?0:Math.Max(0,c.PairBareBid(id,sprite)),Day=c.Day,Id=id,Sprite=sprite,Tag=tag,Estimate=estimate}:null;
        }
        public bool Place(IStationCounter c,int currentEstimate,bool sellToday)
        {
            if(!sellToday && !c.Morning || Quote(c,Id,Sprite,currentEstimate,NetworkRate)?.Encode()!=Encode()) return false;
            Step=sellToday?WindowStep.Floor:WindowStep.Display;
            c.Data[StockKey]=Encode();return true;
        }
        public bool Withdraw(IStationCounter c)
        {
            if(!Holds || Current(c.Data)?.Encode()!=Encode() || c.Delivered(Order)) return false;
            if(c.Day==Day && c.Morning){c.Data.Remove(StockKey);return true;}
            Step=WindowStep.Released;c.Data[StockKey]=Encode();return true;
        }
        public void Resume(IStationCounter c,ref int cash,bool interested,Action<string,int,string,string> deliver)
        {
            if(!Holds || c.Day<Day || Current(c.Data)?.Encode()!=Encode()) return;
            if(!c.Delivered(Order))
            {
                if(c.Day>Day+1){Withdraw(c);return;}
                // A refused collection keeps its premium only through the display day.
                // A completed removal has already bound the price and bypasses this branch.
                if(c.Day>Day && Step!=WindowStep.Floor)
                {
                    High=false;Step=WindowStep.Floor;c.Data[StockKey]=Encode();
                }
                if(!c.Open || !c.InventoryReady) return;
                if(Step==WindowStep.Display)
                {
                    if(!interested) return;
                    High=true;Step=WindowStep.Premium;c.Data[StockKey]=Encode();
                }
                if((long)cash+Price>int.MaxValue) return;
                deliver(Order,Id,Sprite,Tag);
                if(!c.Delivered(Order)) return;
            }
            if(!WorkshopReceipts.PaymentPosted(c.Data,Order) && (long)cash+Price>int.MaxValue) return;
            WorkshopReceipts.PostCash(c.Data,ref cash,Order,false,Price-NetworkFee);
            WorkshopRank.Settled(c.Data,"window",Order,c.Day,Price-NetworkFee-Estimate,false);
            Step=WindowStep.Paid;c.Data[StockKey]=Encode();
        }
        // Keep the current referral while the player chooses next cycle's card.
        private static string CardKey(int end)=>SampleKey+"_"+((end/3)%2);
        private static string? Card(Dictionary<string,string> data,int end)
        {
            string prefix=end.ToString(CultureInfo.InvariantCulture)+"/";
            if(!data.TryGetValue(CardKey(end),out string row) || !row.StartsWith(prefix,StringComparison.Ordinal)) return null;
            int start=row.IndexOf('/',prefix.Length);
            return start<0?null:row.Substring(start+1);
        }
        public static string? OnDisplay(Dictionary<string,string> data,int day)=>Card(data,RegistrationJig.CycleEnd(day));
        public static bool PinnedThisCycle(Dictionary<string,string> data,int day)=>OnDisplay(data,day)!=null;
        public static string? Referral(Dictionary<string,string> data,int day)=>Card(data,RegistrationJig.CycleEnd(day)-3);
        public static bool CanUnpin(IStationCounter c)=>c.Morning && c.Data.TryGetValue(CardKey(RegistrationJig.CycleEnd(c.Day)),out string row) &&
            row.StartsWith(FormattableString.Invariant($"{RegistrationJig.CycleEnd(c.Day)}/{c.Day}/"),StringComparison.Ordinal);
        public static bool Unpin(IStationCounter c)=>CanUnpin(c) && c.Data.Remove(CardKey(RegistrationJig.CycleEnd(c.Day)));
        public static bool Pin(IStationCounter c,string card)
        {
            if(!c.Morning || c.Day<1 || PinnedThisCycle(c.Data,c.Day) || Current(c.Data)?.Blocks(c.Day)==true) return false;
            bool pair=c.Data.TryGetValue(StationPair.BookKey,out string spreads) && spreads.Split(';').Contains(card);
            if(!pair && !WorkshopSample.Pages(c.SampleBook).Any(s=>s.Encode()==card)) return false;
            int end=RegistrationJig.CycleEnd(c.Day);
            c.Data[CardKey(end)]=FormattableString.Invariant($"{end}/{c.Day}/{card}");return true;
        }
        public static WorkshopSample? ReferredSample(ITicketCounter c)
        {
            string? card=c is IStationCounter s?Referral(s.Data,c.Day):null;
            return card==null?null:WorkshopSample.Pages(c.SampleBook).FirstOrDefault(p=>p.Encode()==card);
        }
    }
}
