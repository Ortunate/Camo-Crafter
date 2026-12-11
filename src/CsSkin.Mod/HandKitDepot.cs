using CsSkin.Core;

namespace CsSkin.Mod
{
    internal static partial class HandKit
    {
        internal static bool DepotAccess=>SeriesAccess && DepotBatch.Unlocked(tickets.Data);
        internal static void OpenDepot()=>DepotCard(false);
        private static void DepotCard(bool contrast)
        {
            RecoverTicket();
            var current=DepotBatch.Current(tickets.Data);
            if(!DepotAccess && current==null){Open();return;}
            bool receipt=current!=null && (!DepotAccess || current.Blocks(tickets.Day));
            string issue="";
            var order=receipt?current:DepotBatch.Quote(tickets,contrast,out issue,NetworkRate);
            const int suppliedPaint=DepotBatch.Pieces*BoxCutterTreatment.Dose;
            string identity=order==null?L("depot_title"):L("sheet_depot_stock",order.Sample.Day,DepotBatch.Pieces,suppliedPaint);
            string settlement=order==null?ShopCash():order.Paid?L("sheet_shop_received",order.NetPayment):L("sheet_depot_due",order.Due,order.Payment);
            var b=BeginBusiness(35,"depot_title",identity,settlement,"work_order_folder");
            bool visible=false;
            if(order!=null)
            {
                visible=AddSampleImage(b,BoxCutterTreatment.SpriteName,order.Sample.Left,L("depot_cutters"),2);
                visible=AddSampleImage(b,StationPair.Mate,order.Sample.Right,L("depot_knife"),2) && visible;
                b.AddLabel(L("depot_terms",order.Sample.Day,order.Day,order.Due,order.Wallet))
                    .AddLabel(L("depot_power",order.Booster))
                    .AddLabel(L("depot_shift",order.Wallet-3*DepotBatch.DedicatedFee,order.Payment,DepotBatch.DedicatedFee));
                int floor=order.Wallet-3*DepotBatch.DedicatedFee;
                if(!receipt && floor!=order.Payment)
                {
                    int sharedCash=floor-EnamelBatch.Fee(floor,order.NetworkRate);
                    b.AddLabel(L("depot_shared_estimate",floor,sharedCash,sharedCash-DepotBatch.Charge*DepotBatch.EnergyValuePerPoint));
                }
                b.AddLabel(L("depot_energy_margin",order.Payment,order.NetworkRate,order.Payment-order.NetPayment,
                    order.NetPayment,DepotBatch.Charge,DepotBatch.EnergyValuePerPoint,order.EstimatedProfit,
                    L(order.EstimatedProfit>0?"depot_day_counts":"depot_day_excluded"),L(order.Paid?"depot_cash_received":"depot_cash_quote")));
                if(receipt)b.AddLabel(L("depot_receipt",order.Done,suppliedPaint-BoxCutterTreatment.Dose*order.Done,order.Paid?order.NetPayment:0,order.Paid?order.Wallet-order.Payment:order.Wallet));
            }
            if(issue!="")b.AddLabel(L(issue));
            if(!receipt && DepotBatch.HasContrastDate(tickets.Day))
                b.AddButton(L(contrast?"depot_standard":"depot_contrast"),()=>DepotCard(!contrast));

            if(!receipt)b.AddButton(L("depot_confirm"),()=>{
                if(DepotAccess && visible && order!=null && order.Confirm(tickets)){b.Handle.Close();RecoverTicket();}
                else DepotCard(contrast);
            },"sign");
            b.AddButton(L("close"),b.Handle.Close,"workshop_close").ShowBusiness(35);
            b.Handle.Get("sign")?.SetInteractable(visible && issue=="");
        }
    }
}
