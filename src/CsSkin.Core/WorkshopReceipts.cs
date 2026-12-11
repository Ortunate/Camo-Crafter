using System;
using System.Collections.Generic;
using System.Globalization;

namespace CsSkin.Core
{
    // Three fixed slots in the run's normal mod data. An order that spent resources cannot be rebooked that day.
    public static class WorkshopReceipts
    {
        private const string Delivery = "cs_skin:workshop_delivery";
        public static bool Delivered(Dictionary<string,string> data, string order) =>
            data.TryGetValue(DeliverySlot(order), out var value) && value == order;

        private static string DeliverySlot(string order)=>order.StartsWith("crew/",StringComparison.Ordinal)?"cs_skin:crew_delivery":Delivery;
        public static void ReserveDeliverySlot(Dictionary<string,string> data)=>ReserveDeliverySlot(data,"");
        public static void ReserveDeliverySlot(Dictionary<string,string> data,string order)
        {
            string key=DeliverySlot(order);
            if (!data.ContainsKey(key)) data.Add(key, "");
        }

        public static bool RemoveForBuyer<T>(Dictionary<string,string> data, string order, List<T> items, T item)
        {
            if (Delivered(data, order) || !items.Remove(item)) return false;
            // Existing slot and precomputed string. No callbacks or save boundary between removal and proof.
            data[DeliverySlot(order)] = order;
            return true;
        }

        public static bool RemovePair<T>(Dictionary<string,string> data,string order,List<T> items,T first,T second)
            => RemoveLot(data,order,items,new[]{first,second});
        public static bool RemoveLot<T>(Dictionary<string,string> data,string order,List<T> items,T[] lot)
        {
            if(lot.Length<1 || lot.Length>3 || Delivered(data,order)) return false;
            int[] indices=Array.ConvertAll(lot,items.IndexOf);
            Array.Sort(indices);
            if(indices[0]<0) return false;
            for(int i=1;i<indices.Length;i++) if(indices[i]==indices[i-1]) return false;
            ReserveDeliverySlot(data,order);
            for(int i=indices.Length-1;i>=0;i--) items.RemoveAt(indices[i]);
            data[DeliverySlot(order)]=order;
            return true;
        }

        public static int PostCash(Dictionary<string,string> data, ref int balance, string order, bool supplies, int delta)
        {
            string key = supplies ? "cs_skin:workshop_supplies" : "cs_skin:workshop_payment";
            string prefix = order + "/" + delta.ToString(CultureInfo.InvariantCulture) + "/";
            if (data.TryGetValue(key, out var saved) && saved.StartsWith(prefix, StringComparison.Ordinal))
                return int.Parse(saved.Substring(prefix.Length), NumberStyles.Integer, CultureInfo.InvariantCulture);
            int after = checked(balance + delta);
            if (delta < 0 && after < 0) throw new InvalidOperationException("Workshop supplies require available cash.");
            // Store the immutable posting and then assign the native field. Both happen on the shop thread,
            // without invoking game code between them. A later native cash transaction is independent.
            data[key] = prefix + after.ToString(CultureInfo.InvariantCulture);
            balance = after;
            return after;
        }

        public static bool PaymentPosted(Dictionary<string,string> data, string order) =>
            data.TryGetValue("cs_skin:workshop_payment", out var value) && value.StartsWith(order + "/", StringComparison.Ordinal);

        public static bool SuppliesPosted(Dictionary<string,string> data, string order, int fee) =>
            data.TryGetValue("cs_skin:workshop_supplies", out var value) &&
            value.StartsWith(order + "/" + (-fee).ToString(CultureInfo.InvariantCulture) + "/", StringComparison.Ordinal);
    }
}
