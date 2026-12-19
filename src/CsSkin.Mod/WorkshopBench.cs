using System;
using System.Linq;
using CsSkin.Core;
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

        private static GameItem[] BenchStock(bool occupied)
        {
            var grid=WorkshopInventory.Main;
            return grid==null || !ArtisanOpen || occupied
                ? Array.Empty<GameItem>() : grid.childItems.Where(i=>FreeOnShelf(i,grid)).ToArray();
        }

        private static void OpenWorkbench()
        {
            bool occupied=WorkshopTicket.HoldsDailyBench(tickets);
            DrawWorkbench(BenchStock(occupied),WorkshopOrderBook.HasOwnedKit,occupied);
        }

        private static void DrawWorkbench(GameItem[] list,bool owned,bool occupied)
        {
            var data=tickets.Data;
            int day=tickets.Day;
            int index=Array.FindIndex(list,i=>i.uniqueId==benchSelection);
            if(index<0)index=0;
            var piece=list.Length==0?null:list[index];
            if(piece!=null)benchSelection=piece.uniqueId;
            var name=piece?.name;
            var spriteName=piece?.spritePath;
            var b=workshopBench.Open("workshop_title",502,356,passiveRefresh);
            bool valid=HandKitStock.Read(Ledger(),out var stock);
            bool current()=>workshopBench.Current(b) && ArtisanOpen && ReferenceEquals(data,tickets.Data) && day==tickets.Day;
            b.AddLabel(valid?L("kit_stock",stock.Marks):L("kit_invalid"),"stock");
            void preview()
            {
                if(!current() || !owned || !valid || piece==null)return;
                if(piece.uniqueId==benchSelection && piece.spritePath==spriteName && FreeEligible(piece) && WorkshopOrderBook.HasOwnedKit)
                    Select(piece);
                else RefreshBusinessDesks();
            }
            b.AddButton(L("skin_harbor_teal"),preview,"swatch");
            b.Last.SetInteractable(piece!=null && valid && owned);
            Register(b.Last,EventTriggerType.BeginDrag,()=>dragging=true);
            Register(b.Last,EventTriggerType.Drag,()=>{});
            Register(b.Last,EventTriggerType.EndDrag,()=>dragging=false);
            b.AddLabel(L("wb_shelf"),"shelf").AddLabel((piece==null?0:index+1)+" / "+list.Length,"position");
            if(piece==null)b.AddLabel(L(occupied?"wb_occupied":"wb_empty"),"empty");
            else
            {
                var sprite=RenderHandler.LoadFromAtlas(piece.spriteAtlasPath,piece.spritePath);
                if(sprite!=null)b.AddImage(sprite,192,48,"workpiece");
                b.AddLabel(piece.name+" #"+piece.uniqueId,"name");
            }
            void step(int delta)
            {
                if(!current() || list.Length<=1)return;
                benchSelection=list[(index+delta+list.Length)%list.Length].uniqueId;
                OpenWorkbench();
                if(treatment.WatchesShelf)treatment.CheckShelf!(WorkshopOrderBook.HasOwnedKit);
            }
            b.AddButton("<",()=>step(-1),"prev");b.Last.SetInteractable(list.Length>1);
            b.AddButton(L("wb_preview"),preview,"apply");b.Last.SetInteractable(piece!=null && valid && owned);
            if(!owned)b.Last.SetTooltip(L("enamel_missing_kit"));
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
            ShowForm(b,true,layout:WorkshopLayout,show:!passiveRefresh);
            workshopBench.CheckShelf=hasKit=>{
                if(!ReferenceEquals(data,tickets.Data) || !ArtisanOpen){b.Handle.Close();return;}
                bool held=WorkshopTicket.HoldsDailyBench(tickets);
                var next=BenchStock(held);
                if(owned!=hasKit || occupied!=held || day!=tickets.Day || valid!=HandKitStock.Read(Ledger(),out _) ||
                    piece?.name!=name || piece?.spritePath!=spriteName || piece!=null && piece.uniqueId!=benchSelection ||
                    !list.SequenceEqual(next))DrawWorkbench(next,hasKit,held);
            };
        }
    }
}
