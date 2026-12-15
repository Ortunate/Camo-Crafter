using System;
using System.Linq;
using UnityEngine.EventSystems;

namespace CsSkin.Mod
{
    internal static partial class HandKit
    {
        private static int benchSelection;
        private static readonly FormSlot[] WorkshopLayout={
            new FormSlot("stock",24,10,303,25,16),new FormSlot("swatch",345,10,122,25,14),
            new FormSlot("shelf",26,54,214,20,14),new FormSlot("position",245,54,50,20,14),
            new FormSlot("workpiece",64,85,192,48,0),new FormSlot("empty",36,87,246,60,15),
            new FormSlot("name",38,145,244,24,16),new FormSlot("prev",22,184,44,32,16),
            new FormSlot("apply",72,184,166,32,15),new FormSlot("next",244,184,44,32,16),
            new FormSlot("trade",322,54,140,20,14),new FormSlot("jobs",317,84,150,30,14),
            new FormSlot("samples",317,119,150,30,14),new FormSlot("display",317,154,150,30,14),
            new FormSlot("series",317,189,150,30,14),new FormSlot("depot",317,224,150,30,14),
            new FormSlot("paint",22,236,126,28,14),new FormSlot("strip",157,236,131,28,14),
            new FormSlot("palette",22,271,126,26,14),new FormSlot("jig",157,271,131,26,14),
            new FormSlot("status",316,265,153,32,13)
        };

        private static void OpenWorkbench()
        {
            var list=WorkshopInventory.Main?.childItems.Where(FreeEligible).ToArray()??Array.Empty<GameItem>();
            int index=Array.FindIndex(list,i=>i.uniqueId==benchSelection);
            if(index<0)index=0;
            var piece=list.Length==0?null:list[index];
            if(piece!=null)benchSelection=piece.uniqueId;
            var b=workshopBench.Open("workshop_title",502,356);
            bool valid=CsSkin.Core.HandKitStock.Read(Ledger(),out var stock);
            b.AddLabel(valid?L("kit_stock",stock.Marks):L("kit_invalid"),"stock");
            void preview()
            {
                if(piece!=null && FreeEligible(piece)){Select(piece);return;}
                OpenWorkbench();
            }
            b.AddButton(L("skin_harbor_teal"),preview,"swatch");
            Register(b.Last,EventTriggerType.BeginDrag,()=>dragging=true);
            Register(b.Last,EventTriggerType.Drag,()=>{});
            Register(b.Last,EventTriggerType.EndDrag,()=>dragging=false);
            b.AddLabel(L("wb_shelf"),"shelf").AddLabel((piece==null?0:index+1)+" / "+list.Length,"position");
            if(piece==null)b.AddLabel(L("wb_empty"),"empty");
            else
            {
                var sprite=RenderHandler.LoadFromAtlas(piece.spriteAtlasPath,piece.spritePath);
                if(sprite!=null)b.AddImage(sprite,192,48,"workpiece");
                b.AddLabel(piece.name+" #"+piece.uniqueId,"name");
            }
            void step(int delta)
            {
                if(list.Length>0)benchSelection=list[(index+delta+list.Length)%list.Length].uniqueId;
                OpenWorkbench();
            }
            b.AddButton("<",()=>step(-1),"prev");b.Last.SetInteractable(list.Length>1);
            b.AddButton(L("wb_preview"),preview,"apply");b.Last.SetInteractable(piece!=null && valid);
            Register(b.Last,EventTriggerType.Drop,()=>{if(dragging)preview();});
            b.AddButton(">",()=>step(1),"next");b.Last.SetInteractable(list.Length>1);
            b.AddLabel(L("wb_office"),"trade").AddButton(L("jobs_title"),ShowTickets,"jobs")
                .AddButton(L("sample_book"),()=>OpenSampleBook(),"samples").AddButton(L("window_title"),DisplayCard,"display");
            if(SeriesAccess)b.AddButton(L("wb_series"),OpenSeries,"series");
            if(DepotAccess)b.AddButton(L("wb_depot"),OpenDepot,"depot");
            b.AddButton(L("wb_mix"),EnamelCard,"paint").AddButton(L("wb_strip"),OpenDealer,"strip");
            if(CsSkin.Core.MeshPalette.Unlocked(tickets.SampleBook))b.AddButton(L("wb_palette"),()=>OpenPalette(CsSkin.Core.MeshTint.Dark),"palette");
            if(CsSkin.Core.RegistrationJig.Unlocked(tickets.SampleBook))b.AddButton(L("wb_jig"),OpenJig,"jig");
            if(Settings.Invalid)b.AddLabel(L("cfg_invalid_short"),"status");
            ShowForm(b,true,layout:WorkshopLayout);
        }
    }
}
