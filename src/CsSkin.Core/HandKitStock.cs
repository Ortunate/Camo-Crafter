using System.Globalization;

namespace CsSkin.Core
{
    public readonly struct HandKitStock
    {
        public int Marks { get; }
        public int LastDay { get; }
        public MeshTint Tint { get; }
        public int BlendMarks { get; }
        private HandKitStock(int marks, int lastDay, MeshTint tint=MeshTint.Standard, int blend=0)
        { Marks = marks; LastDay = lastDay; Tint=tint; BlendMarks=blend; }

        public static bool Read(string raw, out HandKitStock stock)
        {
            stock = new HandKitStock(BoxCutterTreatment.TinCapacity, -1);
            if (raw.Length == 0) return true;
            string[] fields = raw.Split('|');
            bool palette=fields.Length == 5 && fields[0]=="2" && (fields[3]=="d" || fields[3]=="l");
            if ((!palette && (fields.Length != 3 || fields[0] != "1")) ||
                !int.TryParse(fields[1], NumberStyles.None, CultureInfo.InvariantCulture, out int marks) ||
                !int.TryParse(fields[2], NumberStyles.None, CultureInfo.InvariantCulture, out int day) ||
                marks < 0 || marks > BoxCutterTreatment.TinCapacity || day < 0) return false;
            int blend=0;
            if (palette && (!int.TryParse(fields[4],NumberStyles.None,CultureInfo.InvariantCulture,out blend) ||
                blend>MeshPalette.Yield)) return false;
            stock = new HandKitStock(marks, day, palette ? (fields[3]=="d" ? MeshTint.Dark : MeshTint.Light) : MeshTint.Standard,blend);
            return true;
        }

        public bool TryBook(int day, out string booked) => TryReserve(day, 1, BoxCutterTreatment.Dose, out booked);
        public bool AdjustTeal(int delta,out string next)
        {
            next="";
            if (Marks+delta<0 || Marks+delta>BoxCutterTreatment.TinCapacity) return false;
            next=Encode(Marks+delta,System.Math.Max(0,LastDay),Tint,BlendMarks);
            return true;
        }
        internal string ReleaseLast(int day) => Encode(Marks,day-1,Tint,BlendMarks);
        internal string RackBooking(int end,int teal) => Encode(Marks-teal,end,Tint,BlendMarks);

        private static string Encode(int marks,int last,MeshTint tint,int blend) => tint == MeshTint.Standard ?
            string.Format(CultureInfo.InvariantCulture,"1|{0}|{1}",marks,last) :
            string.Format(CultureInfo.InvariantCulture,"2|{0}|{1}|{2}|{3}",marks,last,tint==MeshTint.Dark ? "d" : "l",blend);

        public bool TryMix(int day, MeshTint tint, out string booked)
        {
            booked="";
            if (Tint!=MeshTint.Standard || (tint!=MeshTint.Light && tint!=MeshTint.Dark) ||
                !TryReserve(day,1,0,out _)) return false;
            booked=Encode(Marks,day,tint,MeshPalette.Yield);
            return true;
        }
        public bool RestockBlend(out string next)
        {
            next="";
            if(Tint==MeshTint.Standard || BlendMarks+4>MeshPalette.Yield) return false;
            next=Encode(Marks,LastDay,Tint,BlendMarks+4);
            return true;
        }

        public bool TryReserve(int day, int sessions, int ownMarks, out string booked) =>
            TryReserve(day,sessions,ownMarks,out booked,0);
        public bool TryReserve(int day, int sessions, int ownMarks, out string booked, int blendMarks)
        {
            booked = "";
            if (day < 0 || day >= int.MaxValue || day <= LastDay || sessions < 1 || sessions > 2 ||
                ownMarks < 0 || ownMarks > Marks || blendMarks<0 || blendMarks>BlendMarks) return false;
            booked = Encode(Marks - ownMarks,day + sessions - 1,Tint,BlendMarks-blendMarks);
            return true;
        }
    }
}
