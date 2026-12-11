using System;
using System.Globalization;
using System.Linq;

namespace CsSkin.Core
{
    public enum TicketStep { Signed, Preparing, Drying, Collecting, Paying, Paid, Returning, Returned, Archived }

    public interface ITicketCounter
    {
        int Day { get; }
        bool Open { get; }
        int Cash { get; }
        string Record { get; set; }
        string Tin { get; set; }
        string SampleBook { get; set; }
        bool InventoryReady { get; }
        // null means the identified item is outside the available stock grid.
        string? Item(int id);
        int BareBid(int id);
        void Coat(int id, ItemSkinState treatment);
        bool Delivered(string order);
        void Deliver(string order, int id);
        int PostCash(string order, bool supplies, int delta);
        bool PaymentPosted(string order);
        bool SuppliesPosted(string order, int fee);
    }

    public interface IAttendedCounter
    {
        IOrderVisits? Visits { get; }
    }
    public interface IOrderVisits
    {
        bool Sign(string kind,int day,int due,int price,bool reserveNow);
        bool Reserve(string kind,int day,int due,int price);
        bool AtPickup(string kind,int day);
        void Close(string kind,int day,bool paid);
    }

    public sealed class WorkshopTicket
    {
        public TicketStep Step { get; private set; }
        public int StartDay { get; private set; }
        public int ItemId { get; private set; }
        public int Basis { get; private set; }
        public bool Service => ItemId == 0;
        public WorkshopSample? Reference { get; private set; }
        public string? IncomingPatch { get; private set; }
        public bool Restoration => IncomingPatch != null;
        public MeshTint Tint { get; private set; }
        public bool PaletteOrder => Tint != MeshTint.Standard;
        public string Sprite => PaletteOrder ? MeshPalette.Sprite : Reference != null || Restoration ? "crowbar" : BoxCutterTreatment.SpriteName;
        public bool Clip { get; private set; }
        public int Passes { get; private set; } = 1;
        public int Due => StartDay + Passes - 1;
        private int RequiredMarks(int passes) => (Sprite == "crowbar" ? 2 : 1) * (passes==1 ? 4 : 6);
        public int Marks => RequiredMarks(Passes);
        public int Fee => 4 * Passes;
        // Written into the quote before signature. Grades 1/2/3 are detail, basic and extended.
        private int brief;
        public bool Daily => brief != 0;
        public bool WalkInCustomer { get; private set; }
        public static WorkshopTicket SuppliedToday(ITicketCounter c)
        {
            var offer=Offer(c.Day,0,0).AtDailyRates();
            offer.WalkInCustomer=WorkshopSample.Pages(c.SampleBook).Any(p=>p.OwnerSupplied && p.ReferenceDay==-1);
            return offer;
        }
        public bool AllowsSecond => !Daily || brief == 3;
        public WorkshopTicket AtDailyRates()
        {
            if (Step != TicketStep.Signed || previousTin.Length != 0) throw new InvalidOperationException();
            brief = 1 + (Math.Max(1, StartDay) - 1) % 3;
            return this;
        }
        private bool Matches(bool clip) => PaletteOrder ? Tint == MeshTint.Dark : clip == (Reference?.State.KeepStripe ?? true);
        private int DailyBase(int passes)
        {
            if (!Service) return Basis + (passes == 2 ? 64 : 30);
            if (PaletteOrder) return passes == 2 ? 62 : 34;
            return 22 * passes;
        }
        private int DailyPremium(int passes) => Service ? (brief == 2 ? 3 : 6) * passes : 8;
        public int NetworkRate { get; private set; }
        public void QuoteNetwork(int rate)
        {
            if(rate!=5 && rate!=8 && rate!=12)throw new ArgumentOutOfRangeException(nameof(rate));
            NetworkRate=rate;
        }
        public int FeeBase(bool clip,int passes)=>Math.Max(0,QuoteGross(clip,passes)-Basis-(PaletteOrder?PaintValue(passes):0));
        public int Commission(bool clip,int passes)=>EnamelBatch.Fee(FeeBase(clip,passes),NetworkRate);
        public int OperatingProfit(bool clip,int passes) => QuoteGross(clip,passes) - 4 * passes - Basis - PaintValue(passes) - Commission(clip,passes);
        public int PaintValue(int passes) => PaletteOrder ? 3 * RequiredMarks(passes) : Service ? 0 : 5 * RequiredMarks(passes) / 2;
        public int QuoteGross(bool clip,int passes) => (Daily ? DailyBase(passes) : BasePay) + PreferenceTip(clip,passes);
        public int BasePay => Daily ? DailyBase(Passes) : Service ? 22 : Basis + Math.Min(8, Basis / 2);
        public int TipLimit => Daily ? DailyPremium(Passes) : Service ? 6 : Math.Min(140 - BasePay, Math.Min(44, Basis / 2) - (BasePay - Basis));
        public int Wallet => Daily ? DailyBase(AllowsSecond ? 2 : 1) + DailyPremium(AllowsSecond ? 2 : 1) : BasePay + Math.Min(6, TipLimit);
        public int RemainingWallet(ITicketCounter c) => Step == TicketStep.Paid ||
            Step == TicketStep.Paying && c.PaymentPosted(OrderKey) ? Wallet - Gross : Wallet;
        private int PreferenceTip(bool clip, int passes) =>
            Daily ? (Matches(clip) ? DailyPremium(passes) : 0) :
            (PaletteOrder ? Tint == MeshTint.Dark : Service ? clip == (Reference?.State.KeepStripe ?? true) : passes == 2) ? Math.Min(6, TipLimit) : 0;
        public int Tip => PreferenceTip(Clip,Passes);
        public int Gross => BasePay + Tip;
        public int Net => Gross - Fee - Commission(Clip,Passes);
        public int PaidDayCash => checked(cashAtPickup + (Service ? Net : Gross - Commission(Clip,Passes)));
        public int CashBefore { get; private set; }
        private int cashAtPickup;
        private string previousTin = "";
        private string bookedTin = "";
        private int version = 3;
        private string OrderKey => (Daily ? "daily1:" + brief + ":" : "") + FormattableString.Invariant($"{StartDay}:{ItemId}:{Basis}:{Passes}:{(Clip ? 1 : 0)}") +
            (PaletteOrder ? ":palette:" + Tint : Restoration ? ":restore" : Reference == null ? "" : ":return:" + Reference.Encode());
        public bool Finished => Step == TicketStep.Paid || Step == TicketStep.Returned || Step == TicketStep.Archived;
        public bool LegacyUnverified => version == 1 && (Step == TicketStep.Paying || Step == TicketStep.Preparing && !Service);
        public void ArchiveLegacy(ITicketCounter c)
        {
            if (LegacyUnverified && c.Record == Encode()) Save(c, TicketStep.Archived);
        }

        // These are the actual detail rows of the confirmation card in both locales.
        public string[] ConfirmationLines(Func<string, object[], string> localize, bool clip, int passes)
        {
            int fee = 4 * passes;
            int tip = PreferenceTip(clip,passes);
            int gross = BasePay + tip;
            string quote = localize("jobs_quote", new object[] { BasePay, tip, fee, gross - fee });
            string inputs = localize(PaletteOrder ? "palette_inputs" : Service ? "jobs_inputs_service" : "jobs_inputs_stock", new object[] {
                RequiredMarks(passes), passes, WearCalculator.Format(Result(clip, passes).WearUnits), StartDay + passes - 1 });
            if (Daily)
            {
                gross=QuoteGross(clip,passes);
                return new[] { inputs,
                    localize(Service ? "daily_service_cash" : "daily_stock_cash",new object[]{Wallet,gross,fee,(Service ? gross-fee : gross)-Commission(clip,passes)}),
                    localize("daily_margin",new object[]{Basis,PaintValue(passes),fee,OperatingProfit(clip,passes)}) };
            }
            if (Service) return new[] { quote, inputs };
            string timing = passes == 1
                ? localize("jobs_stock_today", new object[] { Basis, fee, gross })
                : localize("jobs_stock_tomorrow", new object[] { Basis, fee, gross,
                    (tip - 4).ToString("+0;-0;0", CultureInfo.InvariantCulture) });
            return new[] { quote, inputs, timing };
        }

        public static ItemSkinState Treatment(bool clip, int passes)
        {
            var first = BoxCutterTreatment.Preview(clip);
            int improved = Math.Min(first.WearUnits, Math.Max(400 + 4 * BoxCutterTreatment.StarterImpurity / 10, first.WearUnits - 1000));
            return passes == 1 ? first : new ItemSkinState(first.SkinId, improved, first.Seed, clip);
        }

        public static WorkshopTicket Offer(int day, int id, int basis)
        {
            if (day < 0 || day >= int.MaxValue - 2 || id < 0 ||
                (id == 0 ? basis != 0 : basis < 1 || basis + (long)Math.Min(8, basis / 2) > 140))
                throw new ArgumentOutOfRangeException();
            return new WorkshopTicket { StartDay = day, ItemId = id, Basis = basis };
        }

        public ItemSkinState Result(bool clip, int passes)
        {
            if (PaletteOrder) return MeshPalette.Coat(Tint,passes);
            var coat = Treatment(clip, passes);
            return IncomingPatch == null ? coat : coat.WithCrowbarPatch(clip ? IncomingPatch : CrowbarRestoration.Uniform);
        }
        public static WorkshopTicket PaletteTrial(int day, MeshTint tint)
        {
            if (tint!=MeshTint.Dark && tint!=MeshTint.Light) throw new ArgumentOutOfRangeException(nameof(tint));
            var ticket=Offer(day,0,0);
            ticket.Tint=tint;
            ticket.version=6;
            return ticket;
        }

        public static WorkshopTicket RestoreCrowbar(int day, string patch)
        {
            if (patch == CrowbarRestoration.Uniform || !CrowbarRestoration.Valid(patch))
                throw new ArgumentException("Restoration requires the incoming paint sample.");
            var ticket = Offer(day, 0, 0);
            ticket.IncomingPatch = patch;
            ticket.version = 5;
            return ticket;
        }

        public static WorkshopTicket ReturnVisit(int day, WorkshopSample reference)
        {
            var ticket=Offer(day,0,0);
            if (reference.Day>=day || reference.ReferenceDay < -1)
                throw new ArgumentException("A return visit requires an earlier teal sample.");
            ticket.Reference=reference;
            ticket.version=4;
            return ticket;
        }
        public string Encode() => (Daily ? (WalkInCustomer ? "W1." : "D1.") + brief.ToString(CultureInfo.InvariantCulture) + ":" : "") + FormattableString.Invariant($"{version}/{(int)Step}/{StartDay}/{ItemId}/{Basis}/{(Clip ? 1 : 0)}/{Passes}/{CashBefore}/{cashAtPickup}/{previousTin}/{bookedTin}") +
            (PaletteOrder ? (Tint==MeshTint.Dark ? "/d" : "/l") : Restoration ? "/" + IncomingPatch : Reference == null ? "" : "/" + Reference.Encode()) + (NetworkRate==0?"":"~"+NetworkRate.ToString(CultureInfo.InvariantCulture));
        public static WorkshopTicket Read(string raw)
        {
            int rate=0;
            int marker=raw.LastIndexOf('~');
            if(marker>=0)
            {
                if(!int.TryParse(raw.Substring(marker+1),out rate) || (rate!=5 && rate!=8 && rate!=12))throw new FormatException("Unknown network rate.");
                raw=raw.Substring(0,marker);
            }
            int brief=0;
            bool walkIn=raw.StartsWith("W1.",StringComparison.Ordinal);
            if (walkIn || raw.StartsWith("D1.",StringComparison.Ordinal))
            {
                if (raw.Length<6 || raw[4]!=':' || raw[3]<'1' || raw[3]>'3') throw new FormatException("Invalid daily terms.");
                brief=raw[3]-'0';
                raw=raw.Substring(5);
            }
            var f = raw.Split('/');
            bool repeat=f[0]=="4";
            bool restore=f[0]=="5";
            bool palette=f[0]=="6";
            if (f.Length != (repeat || restore || palette ? 12 : 11) || (!palette && !restore && !repeat && f[0] != "1" && f[0] != "2" && f[0] != "3")) throw new FormatException("Unknown workshop ticket.");
            var n = f.Skip(1).Take(8).Select(x => int.Parse(x, NumberStyles.Integer, CultureInfo.InvariantCulture)).ToArray();
            var t = Offer(n[1], n[2], n[3]);
            if (repeat)
            {
                if (!t.Service) throw new FormatException("Invalid return ticket.");
                t=ReturnVisit(n[1],WorkshopSample.Read(f[11]));
            }
            if (restore)
            {
                if (!t.Service) throw new FormatException("Invalid restoration ticket.");
                t = RestoreCrowbar(n[1], f[11]);
            }
            if (palette)
            {
                if (!t.Service || n[4]!=0 || (f[11]!="d" && f[11]!="l")) throw new FormatException("Invalid palette ticket.");
                t=PaletteTrial(n[1],f[11]=="d"?MeshTint.Dark:MeshTint.Light);
            }
            t.NetworkRate=rate; t.brief=brief;
            if(walkIn && !t.WalkIn) throw new FormatException("Invalid local customer.");
            t.WalkInCustomer=walkIn;
            t.version = int.Parse(f[0], CultureInfo.InvariantCulture);
            if (n[0] < 0 || n[0] > (int)TicketStep.Archived || n[4] < 0 || n[4] > 1 ||
                n[5] < 1 || n[5] > 2 || !HandKitStock.Read(f[9], out _) || !HandKitStock.Read(f[10], out _))
                throw new FormatException("Invalid workshop ticket.");
            t.Step = (TicketStep)n[0]; t.Clip = n[4] == 1; t.Passes = n[5];
            t.CashBefore = n[6]; t.cashAtPickup = n[7]; t.previousTin = f[9]; t.bookedTin = f[10];
            return t;
        }

        private void Save(ITicketCounter c, TicketStep step)
        {
            version = PaletteOrder ? 6 : Restoration ? 5 : Reference == null ? 3 : 4;
            Step = step;
            c.Record = Encode();
        }
        public static bool Available(ITicketCounter c)=>c.Open && BookingFree(c);
        public static bool DailyAvailable(ITicketCounter c)=>c.Open && DailyBenchAvailable(c);
        // Queue generation runs before the native shutter changes the store to OPEN.
        public static bool DailyBenchAvailable(ITicketCounter c)
        {
            if (c.Day<0 || c.Day>=int.MaxValue-2 || !HandKitStock.Read(c.Tin,out var stock) || stock.LastDay>=c.Day) return false;
            if (c is IStationCounter station)
            {
                var pair=StationPair.Current(station.Data);
                var series=StationSeries.Current(station.Data);
                var display=ShopWindow.Current(station.Data);
                if (pair!=null && (pair.Step==PairStep.Booked || c.Day<=pair.Day) ||
                    series!=null && (series.Step==SeriesStep.Booked || c.Day<=series.Day) ||
                    display!=null && (display.Holds || c.Day<=display.Day) ||
                    DepotBatch.Current(station.Data)?.Blocks(c.Day)==true) return false;
            }
            if (c.Record.Length==0) return true;
            var last=Read(c.Record);
            return last.Finished && (c.Day>last.StartDay || c.Day==last.StartDay && last.Step==TicketStep.Returned && last.bookedTin.Length==0);
        }
        internal static bool BookingFree(ITicketCounter c)
        {
            if (c.Day < 0 || c.Day >= int.MaxValue - 2) return false;
            if (c is IStationCounter pair && (StationPair.Current(pair.Data)?.Blocks(c.Day)==true ||
                ShopWindow.Current(pair.Data)?.Blocks(c.Day)==true || StationSeries.Current(pair.Data)?.Blocks(c.Day)==true ||
                DepotBatch.Current(pair.Data)?.Blocks(c.Day)==true)) return false;
            if (c.Record == "") return true;
            var last = Read(c.Record);
            if (!last.Finished || c.Day < last.StartDay) return false;
            if (c.Day == last.StartDay) return last.Step == TicketStep.Returned && last.bookedTin.Length == 0;
            if (last.Daily)
            {
                if(!HandKitStock.Read(c.Tin,out var bench) || bench.LastDay>=c.Day) return false;
                if(last.WalkIn || !last.Service) return true;
            }
            return last.Step == TicketStep.Returned && last.bookedTin.Length==0 ||
                (Math.Max(1,c.Day)-1)/3 > (Math.Max(1,last.StartDay)-1)/3;
        }
        private const string StoryThrough="cs_skin:workshop_visitor_through";
        public static bool StoryAvailable(ITicketCounter c)
        {
            if(!Available(c)) return false;
            if(c is IStationCounter station && station.Data.TryGetValue(StoryThrough,out var end) &&
                int.Parse(end,CultureInfo.InvariantCulture)>=c.Day) return false;
            return !WorkshopSample.Pages(c.SampleBook).Any(s=>s.ReferenceDay!=-1 && RegistrationJig.CycleEnd(s.Day)==RegistrationJig.CycleEnd(c.Day));
        }
        private bool WalkIn => Service && Reference==null && !PaletteOrder && !Restoration;
        public static bool HoldsDailyBench(ITicketCounter c)
        {
            if(!c.Record.StartsWith("D1.",StringComparison.Ordinal) && !c.Record.StartsWith("W1.",StringComparison.Ordinal)) return false;
            return !Read(c.Record).Finished;
        }
        public bool Sign(ITicketCounter c)
        {
            if (Step != TicketStep.Signed || c.Day != StartDay) return false;
            bool available=Daily ? DailyAvailable(c) && (WalkIn || StoryAvailable(c)) : Available(c);
            if (!available ||
                !Service && (c.Cash < 4 || !Bare(c.Item(ItemId)) || c.BareBid(ItemId) != Basis)) return false;
            if (c.Record.Length>0) Read(c.Record).RecordSample(c);
            var referred=ShopWindow.ReferredSample(c);
            if(c is IStationCounter station && WorkshopEnquiry.Select(station,out var lead)==Enquiry.Return) referred=lead;
            if (Reference!=null && WorkshopSample.ReturnReference(c.SampleBook,c.Day)?.Encode()!=Reference.Encode() &&
                referred?.Encode()!=Reference.Encode()) return false;
            if (Restoration && !WorkshopSample.RestorationAvailable(c.SampleBook, c.Day) && referred?.State.OldPatch==null) return false;
            if (PaletteOrder && (!MeshPalette.Unlocked(c.SampleBook) || !HandKitStock.Read(c.Tin,out var tin) ||
                !Reserve(tin,1,4,out _))) return false;
            if((c as IAttendedCounter)?.Visits?.Sign("daily",StartDay,StartDay,BasePay,false)==false)return false;
            Save(c, TicketStep.Signed);
            return true;
        }
        private static bool Bare(string? raw) => raw == "" || raw != null && ItemSkinState.Decode(raw)?.SkinId == "";
        private bool Reserve(HandKitStock tin,int sessions,int marks,out string reservation)
        {
            reservation="";
            return (!PaletteOrder || tin.Tint==Tint) &&
                tin.TryReserve(StartDay,sessions,Service ? 0 : marks,out reservation,PaletteOrder ? marks : 0);
        }
        public bool HasInputs(ITicketCounter c,int passes) => passes>=1 && passes<=(AllowsSecond?2:1) && HandKitStock.Read(c.Tin,out var tin) &&
            Reserve(tin,passes,RequiredMarks(passes),out _) && (Service || c.Cash>=4*passes);
        public bool Start(ITicketCounter c, bool clip, int passes)
        {
            if (Step != TicketStep.Signed || c.Record != Encode() || c.Day != StartDay || !c.Open ||
                passes < 1 || passes > (AllowsSecond ? 2 : 1) || PaletteOrder && clip || !Service && !Bare(c.Item(ItemId))) return false;
            if (!HandKitStock.Read(c.Tin, out var tin) ||
                !Reserve(tin,passes,RequiredMarks(passes),out var reservation) ||
                !Service && c.Cash < 4 * passes) return false;
            if((c as IAttendedCounter)?.Visits?.Reserve("daily",StartDay,StartDay+passes-1,QuoteGross(clip,passes))==false)return false;
            Passes = passes; Clip = clip; CashBefore = c.Cash; previousTin = c.Tin; bookedTin = reservation;
            Save(c, TicketStep.Preparing);
            Resume(c);
            return true;
        }
        public bool CanReturn(ITicketCounter c)=>c.Record==Encode() &&
            (Step==TicketStep.Signed || Step==TicketStep.Drying || Step==TicketStep.Collecting && !Service && !c.Delivered(OrderKey));
        public bool Return(ITicketCounter c)
        {
            if (!CanReturn(c)) return false;
            Save(c, TicketStep.Returning);
            Resume(c);
            return true;
        }

        private void Prepare(ITicketCounter c)
        {
            if (c.Day < StartDay) return;
            bool prepaid = !Service && c.SuppliesPosted(OrderKey, Fee);
            bool mixed = c.Tin == bookedTin && (Service || prepaid || version == 2);
            bool cannotFund = !Service && !prepaid && (c.Day != StartDay || c.Cash < Fee);
            bool cancel = c.Day > Due || cannotFund || (!mixed && c.Tin != previousTin);
            if (!cancel && !Service)
            {
                if (!c.InventoryReady || !prepaid && !c.Open) return;
                string? raw = c.Item(ItemId);
                cancel = !Bare(raw) && raw != Treatment(Clip, 1).Encode();
            }
            if (cancel)
            {
                // An R2 reservation could be on disk before its debit. Keep the paint actually mixed.
                // Clearing an untouched intent allows an unspent booking to be replaced this opening.
                if (!prepaid && !mixed) bookedTin = "";
                Save(c, TicketStep.Returning);
                return;
            }
            if (!Service && !prepaid) c.PostCash(OrderKey, true, -Fee);
            if (!mixed) c.Tin = bookedTin;
            if (!Service)
            {
                var first = Treatment(Clip, 1);
                if (Bare(c.Item(ItemId))) c.Coat(ItemId, first);
                if (c.Item(ItemId) != first.Encode()) throw new InvalidOperationException("Cutter unavailable during preparation.");
            }
            if(Daily && !WalkIn && c is IStationCounter station)
                station.Data[StoryThrough]=RegistrationJig.CycleEnd(StartDay).ToString(CultureInfo.InvariantCulture);
            Save(c, TicketStep.Drying);
        }

        public void Resume(ITicketCounter c)
        {
            if (c.Record != Encode()) return;
            // An interrupted R1 debit or payout left no operation receipt. Replaying it could charge twice.
            if (LegacyUnverified) return;
            var visits=(c as IAttendedCounter)?.Visits;
            if(Finished)visits?.Close("daily",StartDay,Step==TicketStep.Paid);
            if (Step == TicketStep.Preparing) Prepare(c);
            if ((Step == TicketStep.Signed && c.Day > StartDay) || (Step == TicketStep.Drying && c.Day > Due))
                Save(c, TicketStep.Returning);
            if (Step == TicketStep.Returning)
            {
                if (bookedTin.Length != 0 && Passes == 2 &&
                    (c.Day < Due || c.Day == Due && !Service && !c.SuppliesPosted(OrderKey, Fee)) &&
                    HandKitStock.Read(c.Tin, out var held) && held.LastDay==Due)
                    c.Tin = held.ReleaseLast(Due);
                Save(c, TicketStep.Returned);
                visits?.Close("daily",StartDay,false);
                return;
            }
            if (Step == TicketStep.Drying && c.Day == Due && c.Open)
            {
                if(visits?.AtPickup("daily",StartDay)==false)return;
                if (!Service && !c.InventoryReady) return;
                if (!Service && c.Item(ItemId) == null) return;
                if (!Service && c.Item(ItemId) != Treatment(Clip, 1).Encode())
                { Save(c, TicketStep.Returned); return; }
                int credit = Service ? Net : Gross - Commission(Clip,Passes);
                if ((long)c.Cash + credit > int.MaxValue) return;
                cashAtPickup = c.Cash;
                Save(c, TicketStep.Collecting);
            }
            if (Step == TicketStep.Collecting)
            {
                if (!Service && !c.Delivered(OrderKey))
                {
                    if (c.Day > Due) { Save(c, TicketStep.Returned); return; }
                    if (!c.InventoryReady || !c.Open || c.Day < Due || visits?.AtPickup("daily",StartDay)==false) return;
                    string? item = c.Item(ItemId);
                    if (item == null) return;
                    var final = Treatment(Clip, Passes);
                    if (item == Treatment(Clip, 1).Encode() && item != final.Encode()) c.Coat(ItemId, final);
                    if (c.Item(ItemId) != final.Encode()) return;
                    c.Deliver(OrderKey, ItemId);
                    if (!c.Delivered(OrderKey)) return;
                }
                Save(c, TicketStep.Paying);
            }
            if (Step == TicketStep.Paying)
            {
                if (!Service && !c.Delivered(OrderKey)) return;
                int payment = Service ? Net : Gross - Commission(Clip,Passes);
                cashAtPickup = checked(c.PostCash(OrderKey, false, payment) - payment);
                if(c is IStationCounter shop) WorkshopRank.Settled(shop.Data,"daily",OrderKey,c.Day,OperatingProfit(Clip,Passes),Service);
                Save(c, TicketStep.Paid);
                visits?.Close("daily",StartDay,true);
            }
            RecordSample(c);
        }
        private void RecordSample(ITicketCounter c)
        {
            if (Step!=TicketStep.Paid) return;
            string book=c.SampleBook, updated=WorkshopSample.Remember(book,this);
            if (updated!=book) c.SampleBook=updated;
        }
    }
}
