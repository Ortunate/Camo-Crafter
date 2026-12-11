using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CsSkin.Core
{
    public sealed class WorkshopSample
    {
        public int Day { get; }
        public bool OwnerSupplied { get; }
        public int ReferenceDay { get; }
        public bool WalkInCustomer { get; }
        public string Sprite => ReferenceDay == -3 ? MeshPalette.Sprite : ReferenceDay == -1 ? BoxCutterTreatment.SpriteName : "crowbar";
        public ItemSkinState State { get; }

        private WorkshopSample(int day, bool owner, int referenceDay, ItemSkinState state,bool walkIn=false)
        { Day=day; OwnerSupplied=owner; ReferenceDay=referenceDay; State=state; WalkInCustomer=walkIn; }

        public string Encode() => FormattableString.Invariant($"{Day},{(OwnerSupplied ? 1 : 0)},{ReferenceDay},{State.Encode()}") + (WalkInCustomer?",w":"");
        public static WorkshopSample Read(string raw)
        {
            var f=raw.Split(',');
            bool walkIn=f.Length==5 && f[4]=="w" && f[1]=="1" && f[2]=="-1";
            if ((!walkIn && f.Length!=4) || !int.TryParse(f[0], NumberStyles.None,CultureInfo.InvariantCulture,out int day) ||
                (f[1]!="1" && f[1]!="0") || !int.TryParse(f[2],NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out int prior) ||
                prior < -3 || prior >= day) throw new FormatException("Invalid sample card.");
            var state=ItemSkinState.Decode(f[3]);
            if (state==null || (prior == -3 ? state.SkinId!="mesh" || state.Tint==MeshTint.Standard :
                state.SkinId!=BoxCutterTreatment.Finish) || (prior == -2) != (state.OldPatch != null) ||
                prior <= -2 && f[1] != "1") throw new FormatException("Unknown sample recipe.");
            return new WorkshopSample(day,f[1]=="1",prior,state,walkIn);
        }
        public static List<WorkshopSample> Pages(string book) => book.Length==0 ? new List<WorkshopSample>() :
            book.Split(';').Select(Read).ToList();
        public static string Remember(string book, WorkshopTicket ticket)
        {
            if (ticket.Step!=TicketStep.Paid) return book;
            var sample=new WorkshopSample(ticket.StartDay,ticket.Service,ticket.PaletteOrder ? -3 : ticket.Restoration ? -2 : ticket.Reference?.Day ?? -1,
                ticket.Result(ticket.Clip,ticket.Passes),ticket.WalkInCustomer);
            var row=sample.Encode();
            // Each paid order owns its booking day. Reopening a receipt creates no second sample.
            if (book.Split(';').Contains(row)) return book;
            return book.Length==0 ? row : book+";"+row;
        }
        public static WorkshopSample? ReturnReference(string book,int day)
        {
            var pages=Pages(book);
            var used=new HashSet<int>(pages.Select(p=>p.ReferenceDay));
            return pages.LastOrDefault(p=>p.OwnerSupplied && !p.WalkInCustomer && p.ReferenceDay==-1 && !used.Contains(p.Day) &&
                (Math.Max(1,day)-1)/3 > (Math.Max(1,p.Day)-1)/3);
        }
        public static bool RestorationAvailable(string book, int day)
        {
            var referral = Pages(book).LastOrDefault(p => p.ReferenceDay != -1);
            return referral != null && referral.ReferenceDay >= 0 &&
                (Math.Max(1, day) - 1) / 3 > (Math.Max(1, referral.Day) - 1) / 3;
        }
    }
}
