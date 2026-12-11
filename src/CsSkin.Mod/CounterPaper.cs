namespace CsSkin.Mod
{
    internal static partial class HandKit
    {
        private static readonly FormSlot[] StockPaperLayout={
            new FormSlot("scope",23,16,422,48,16),new FormSlot("body",23,72,422,155,15),
            new FormSlot("deliver",23,238,422,32,15)
        };
        private static readonly FormSlot[] SettingsPaperLayout={
            new FormSlot("version",23,16,362,39,16),new FormSlot("binding",23,58,362,68,15),
            new FormSlot("workshop_close",23,140,362,32,15)
        };
        private static void ShowPaper(CustomUIBuilder page)=>FinishDesk(page,page.Handle==folder.Handle?"stock":"settings");
    }
}
