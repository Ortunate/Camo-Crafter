using System.Linq;

namespace CsSkin.Core
{
    public enum Enquiry { Stock, Return, Restoration, Palette, Pair }

    public static class WorkshopEnquiry
    {
        public static Enquiry Select(IStationCounter c,out WorkshopSample? sample)
        {
            sample=ShopWindow.ReferredSample(c);
            string? pinned=ShopWindow.Referral(c.Data,c.Day);
            if(pinned!=null)
            {
                if(sample==null && c.Data.TryGetValue(StationPair.BookKey,out string spreads) &&
                    spreads.Split(';').Contains(pinned)) return Enquiry.Pair;
                if(sample!=null)
                    return sample.State.Tint!=MeshTint.Standard?Enquiry.Palette:
                        sample.State.OldPatch!=null?Enquiry.Restoration:Enquiry.Return;
            }
            if(c.Data.TryGetValue(StationPair.BookKey,out string book))
            {
                int first=StationPair.Read(book.Split(';')[0]).Day;
                int cycle=(RegistrationJig.CycleEnd(c.Day)-RegistrationJig.CycleEnd(first))/3;
                switch(cycle%4)
                {
                    case 1: return Enquiry.Stock;
                    case 2: return Enquiry.Palette;
                    case 3:
                        sample=WorkshopSample.Pages(c.SampleBook).LastOrDefault(s=>s.OwnerSupplied && !s.WalkInCustomer && s.ReferenceDay>=-1 && s.Day<c.Day);
                        if(sample!=null) return Enquiry.Return;
                        return Enquiry.Stock;
                }
            }
            if(RegistrationJig.Unlocked(c.SampleBook)) return Enquiry.Pair;
            if(MeshPalette.Unlocked(c.SampleBook)) return Enquiry.Palette;
            if(WorkshopSample.RestorationAvailable(c.SampleBook,c.Day)) return Enquiry.Restoration;
            sample=WorkshopSample.ReturnReference(c.SampleBook,c.Day);
            return sample!=null?Enquiry.Return:Enquiry.Stock;
        }
    }
}
