using CsSkin.Core;

namespace CsSkin.Mod
{
    internal static partial class HandKit
    {
        // Keep the short, in-place instruction and the page reached by clicking it together.
        internal static (string key,int page) WorkshopNote(string window,bool empty)
        {
            switch(window)
            {
                case "cs_skin.order_folder":case "cs_skin.appointments":case "cs_skin.crew_purchase":
                case "cs_skin.sample_album":case "cs_skin.pair_album":case "cs_skin.collector_quote":
                    return ("note_folder",2);
                case "cs_skin.attendance":return ("note_visits",1);
                // A signed or ready customer slip owns the cup, even at zero shop paint.
                case "cs_skin.coating_tray":return empty && trayIdleKey!=null?("note_refill",3):("note_tray",1);
                case "cs_skin.workshop_bench":case "cs_skin.treatment":
                    return empty?("note_refill",3):("note_stock",5);
                case "cs_skin.case_label":return ("note_case",6);
            }
            const string prefix="cs_skin.business_";
            if(!window.StartsWith(prefix,System.StringComparison.Ordinal))return ("",0);
            switch(window.Substring(prefix.Length))
            {
                case "10":case "11":case "15":case "16":case "17":case "20":return ("note_folder",2);
                case "13":case "14":case "24":return ("note_stock",5);
                case "19":return ("note_visits",1);
                case "23":return ("note_refill",3);
                case "25":case "26":return ("note_enamel",4);
                case "27":case "28":return ("note_mixer",6);
                case "29":return ("note_case",6);
                case "31":return ("note_line",6);
                case "32":case "33":case "34":case "35":return ("note_folder",2);
                default:return ("",0);
            }
        }

        private static bool EmptyPaint=>HandKitStock.Read(tickets.Tin,out var tin) && tin.Marks==0;
        private static string NoteText(string key)=>L(key)+"\n"+L("note_read");
        private static bool AddWorkshopNote(CustomUIBuilder b)
        {
            var owner=b.Handle;
            var note=WorkshopNote(owner.id,EmptyPaint);
            if(note.page==0)return false;
            if(owner==workshopBench.Handle)benchLedger=tickets.Tin;
            b.AddButton("?",()=>{
                if(owner.IsAlive && owner.IsVisible)OpenGuide(WorkshopNote(owner.id,EmptyPaint).page);
            },"guide_note");
            b.Last.SetTooltip(NoteText(note.key));
            return true;
        }

        private static string trayLedger="",benchLedger="";
        private static string? trayIdleKey;
        private static void RefreshTrayStock()
        {
            var bench=workshopBench.Handle;
            if(bench!=null && bench.IsAlive && bench.IsVisible && benchLedger!=tickets.Tin)
            {
                benchLedger=tickets.Tin;
                bool valid=HandKitStock.Read(benchLedger,out var stock);
                bench.Get("stock")?.SetText(valid?L("kit_stock",stock.Marks):L("kit_invalid"));
                bench.Get("guide_note")?.SetTooltip(NoteText(WorkshopNote(bench.id,valid && stock.Marks==0).key));
            }
            var owner=tray.Handle;
            if(owner==null || !owner.IsAlive || !owner.IsVisible)return;
            string current=tickets.Tin;
            if(current==trayLedger)return;
            trayLedger=current;
            if(!HandKitStock.Read(current,out var tin))return;
            owner.Get("reserve")?.SetText(L("bench_reserve",tin.Marks));
            if(trayIdleKey!=null)owner.Get("empty_bed")?.SetText(L(tin.Marks==0?"note_empty":trayIdleKey));
            owner.Get("guide_note")?.SetTooltip(NoteText(WorkshopNote(owner.id,tin.Marks==0).key));
        }
    }
}
