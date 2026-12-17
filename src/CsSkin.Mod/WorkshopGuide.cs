namespace CsSkin.Mod
{
    internal static partial class HandKit
    {
        // Unqualified chrome icons can miss the native paper catalog. Bind the
        // sprites on these two documents only, after their final SetChrome call.
        internal static PaperUI BindPaperIcons(PaperUI paper)
        {
            foreach(var button in paper.Data.chrome)
            {
                switch(button.action)
                {
                    case "close":
                    case "zoom":
                    case "flip_left":
                    case "flip_right":
                        button.sprite=ModEntry.Id+":paper_"+button.action;
                        break;
                }
            }
            return paper;
        }

        // Bound into the existing dossier-compatible folder. Reading is independent
        // of the desk, ticket, visitor and current shop inventory.
        private static PaperUI? guide;

        internal static void OpenGuide(int page)
        {
            if(page<1 || page>6)return;
            if(guide==null || !guide.IsAlive)guide=CreateGuide();
            guide.Show().FlipTo(page-1);
        }

        private static void CloseGuide()
        {
            if(guide?.IsAlive==true)guide.Close();
            guide=null;
        }

        private static PaperUI CreateGuide()
        {
            // Native guide paper, 314 x 402 design pixels. Keep the binding at
            // x <= 31 and the original zoom, close, page indicator and flip buttons.
            var book=PaperUI.Create(ModEntry.Id+":handbook","notebook_manual",471,603,ModEntry.Id);
            void Picture(string sprite,int centre,int width,int height)=>
                book.AddImage(centre-width/2,96-height/2,width,height,ModEntry.Id+":"+sprite,"fit");
            void Arrow(int left,int right)=>book.AddLine(left,96,right,96,1.5f,"#236355","end");
            for(int n=1;n<=6;n++)
            {
                string suffix=n.ToString(System.Globalization.CultureInfo.InvariantCulture);
                book.AddPage(L("guide_title_"+suffix))
                    .AddLocalizedText(38,23,254,17,"guide_name","header","heading_"+suffix,"center",11)
                    .AddLocalizedText(38,42,254,26,"guide_title_"+suffix,"title","title_"+suffix,"center",15)
                    .AddLine(40,66,290,66,1,"#236355");
                switch(n)
                {
                    case 1:
                        Picture("coating_workshop_sign",72,64,32);Arrow(115,134);
                        Picture("work_order_folder",163,32,48);Arrow(193,212);
                        Picture("portable_coating_tray",255,64,48);break;
                    case 2:
                        Picture("work_order_folder",165,32,48);break;
                    case 3:
                        Picture("paint_phone_card",72,64,32);Arrow(112,131);
                        Picture("harbor_teal_refill",163,48,48);Arrow(195,214);
                        Picture("portable_coating_tray",255,64,48);break;
                    case 4:
                        Picture("portable_coating_tray",103,64,48);Arrow(150,180);
                        Picture("harbor_teal_stock_jar",225,48,48);break;
                    case 5:
                        Picture("portable_coating_tray",165,64,48);break;
                    case 6:
                        Picture("closed_loop_mixer",68,40,40);Arrow(99,114);
                        Picture("harbor_teal_stock_jar",146,40,40);Arrow(176,191);
                        Picture("teal_transit_rack",242,72,48);break;
                }
                book.AddLocalizedText(40,132,250,235,"guide_body_"+suffix,"body","body_"+suffix,"left",11);
            }
            return BindPaperIcons(book);
        }
    }
}
