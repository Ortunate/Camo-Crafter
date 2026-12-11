using CsSkin.Core;

namespace CsSkin.Mod
{
    internal static partial class HandKit
    {
        private static string TintLabel(MeshTint tint) => L(tint == MeshTint.Dark ? "palette_dark" : "palette_light");

        private static void OpenPalette(MeshTint selected)
        {
            RecoverTicket();
            bool readable=HandKitStock.Read(tickets.Tin,out var stock);
            bool mixed=readable && stock.Tint!=MeshTint.Standard;
            if(mixed)selected=stock.Tint;
            var draft=MeshPalette.Coat(selected,1);
            var b=BeginBusiness(13,"palette_title",L("palette_piece"),L("sheet_blend",TintLabel(selected)),MeshPalette.Sprite,draft);
            if(!ArtisanOpen || !MeshPalette.Unlocked(tickets.SampleBook) || !readable)
            {
                b.AddLabel(L("kit_invalid")).AddButton(L("close"),b.Handle.Close,"workshop_close").ShowBusiness(13);
                return;
            }
            int day=tickets.Day;
            b.AddLabel(L("palette_intro")).AddLabel(L("palette_bid"))
                .AddLabel(L("palette_lots",mixed ? 6-MeshPalette.MeshInput(selected) : 6,
                    mixed ? 4-MeshPalette.EliteInput(selected) : 4));
            if (!mixed)
                b.BeginRow().AddButton(L("palette_dark"),()=>OpenPalette(MeshTint.Dark))
                    .AddButton(L("palette_light"),()=>OpenPalette(MeshTint.Light)).End();
            b.AddLabel(L("palette_recipe",TintLabel(selected),MeshPalette.MeshInput(selected),MeshPalette.EliteInput(selected),
                WearCalculator.Format(MeshPalette.Impurity(selected)),WearCalculator.Format(draft.WearUnits)));
            bool image=HasBusinessProof(13);
            if (mixed) b.AddLabel(L("palette_jar",TintLabel(selected),stock.BlendMarks));
            else
            {
                b.AddButton(L("palette_mix",day),()=>{
                    MeshPalette.Mix(tickets,day,selected);
                    OpenPalette(selected);
                },"mix");
                bool available=tickets.Open && (tickets.Record=="" || WorkshopTicket.Read(tickets.Record).Finished) &&
                    stock.TryMix(day,selected,out _);
                if (!image || !available)
                {
                    b.Handle.Get("mix")?.SetInteractable(false);
                    b.AddLabel(L(image ? "palette_busy" : "kit_invalid"));
                }
            }
            b.AddButton(L("jobs_title"),ShowTickets).AddButton(L("close"),b.Handle.Close,"workshop_close").ShowBusiness(13);
        }
    }
}
