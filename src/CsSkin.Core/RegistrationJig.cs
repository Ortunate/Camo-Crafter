using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CsSkin.Core
{
    public static class RegistrationJig
    {
        public const int Rent=6, Purchase=30, Supplies=4;
        private const string AccessKey="cs_skin:workshop_jig_v1";
        public const string StockKey="cs_skin:hand_kit_stock_v1";
        public static bool Unlocked(string book) => WorkshopSample.Pages(book).Any(p=>p.State.Tint!=MeshTint.Standard);
        public static int CycleEnd(int day) => (int)Math.Min(int.MaxValue,3L*((Math.Max(1,day)-1)/3+1));
        public static ItemSkinState Proof() => ItemSkinState.RegisteredTeal(
            BoxCutterTreatment.Preview(false).WearUnits,BoxCutterTreatment.StarterSeed);

        // The original acquisition day also prevents a reversed clock from reusing an older rental.
        private static bool Read(Dictionary<string,string> data,out int issued,out bool owned)
        {
            issued=-1; owned=false;
            if (!data.TryGetValue(AccessKey,out string record)) return true;
            var fields=record.Split('|');
            if(fields.Length!=2 || (fields[0]!="rent" && fields[0]!="own") ||
                !int.TryParse(fields[1],NumberStyles.None,CultureInfo.InvariantCulture,out issued)) return false;
            owned=fields[0]=="own";
            return true;
        }
        public static bool Active(Dictionary<string,string> data,int day,out bool owned) =>
            Read(data,out int issued,out owned) && issued>=0 && day>=issued && (owned || day<=CycleEnd(issued));
        public static bool Acquire(Dictionary<string,string> data,ref int cash,int day,bool purchase)
        {
            if(day<0 || !Read(data,out int issued,out bool owned) || owned ||
                issued>=0 && day<=CycleEnd(issued)) return false;
            int price=purchase ? Purchase : Rent;
            if(cash<price) return false;
            data[AccessKey]=(purchase ? "own|" : "rent|")+day.ToString(CultureInfo.InvariantCulture);
            cash-=price;
            return true;
        }
        public static bool CanPrint(Dictionary<string,string> data,int cash,int day,out string booked)
        {
            booked="";
            data.TryGetValue(StockKey,out string raw);
            return cash>=Supplies && Active(data,day,out _) && HandKitStock.Read(raw??"",out var stock) &&
                stock.TryBook(day,out booked);
        }

        // Called inside GameItem.ModifyTag. The supplied setter writes only valueString.
        // Native sprite invalidation and validation run after the material and cash posting.
        public static bool Print(Dictionary<string,string> data,ref int cash,int day,string current,Action<string> setTag)
        {
            if (current!="" && ItemSkinState.Decode(current)?.SkinId!="" ||
                !CanPrint(data,cash,day,out string booked)) return false;
            string coat=Proof().Encode();
            if (!data.ContainsKey(StockKey)) data.Add(StockKey,"");
            setTag(coat);
            data[StockKey]=booked;
            cash-=Supplies;
            return true;
        }
    }
}
