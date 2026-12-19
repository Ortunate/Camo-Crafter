using System.Linq;
using CsSkin.Core;

namespace CsSkin.Mod
{
    internal static partial class HandKit
    {
        private static void TrayCard(GameItem item,bool discard)
        {
            if(!ArtisanOpen || !FinishedStock().Contains(item)){OpenDealer();return;}
            var shop=PlayerStore.Instance;
            var data=tickets.Data;
            data.TryGetValue(PaintDealer.Key,out var jar);
            int day=tickets.Day,id=item.uniqueId,max=PaintDealer.Maximum(item.spritePath);
            string before=ModEntry.Raw(item),sprite=item.spritePath;
            var state=ItemSkinState.Decode(before)!;
            var d=PaintDealer.Read(tickets.Data);
            var b=BeginBusiness(24,"sheet_strip",item.name+" #"+item.uniqueId,L("sheet_strip_cost",PaintDealer.TrayFee,max),item.spritePath,state,item.spriteAtlasPath);
            var source=RenderHandler.LoadFromAtlas(item.spriteAtlasPath,item.spritePath);
            var page=businessPages[24];
            bool valid=HasBusinessProof(24) && source!=null;
            bool same()=>ArtisanOpen && ReferenceEquals(shop,PlayerStore.Instance) && ReferenceEquals(data,tickets.Data) &&
                day==tickets.Day && item.uniqueId==id && item.spritePath==sprite && ModEntry.Raw(item)==before &&
                (data.TryGetValue(PaintDealer.Key,out var current)?current:null)==jar && FinishedStock().Contains(item);
            bool available()=>valid && CounterFree() && !WorkshopTicket.HoldsDailyBench(tickets) &&
                tickets.Cash>=PaintDealer.TrayFee && (discard || d.Fits(state,max)) &&
                HandKitStock.Read(tickets.Tin,out var tin) && tin.TryReserve(day,1,0,out _);
            void expire()
            {
                valid=false;
                page.CheckShelf=null;
                b.Handle.Get("strip")?.SetInteractable(false);
                b.Handle.Get("strip")?.SetText(L("kit_invalid"));
                b.Handle.Get("strip")?.SetTooltip(L("kit_changed"));
                b.Handle.Get("mode")?.SetInteractable(false);
            }
            if(source!=null)b.AddLabel(L("tray_bare")).AddImage(source,source.rect.width*2,source.rect.height*2);
            b.AddLabel(L("tray_terms",day,max,d.Jar?PaintDealer.JarCapacity-d.Reclaim:0))
                .AddLabel(L("tray_quote",AsIs(item)));
            if(!d.Fits(state,max)) b.AddLabel(L("tray_full"));
            if(discard) b.AddLabel(L("tray_disposal",max));
            b.AddButton(L(discard?"tray_keep":"tray_discard"),()=>{
                    if(!page.Current(b) || !valid)return;
                    if(same() && WorkshopOrderBook.HasOwnedKit)TrayCard(item,!discard);
                    else expire();
                },"mode")
                .AddButton(L("tray_strip"),()=>{
                    if(!page.Current(b) || !valid)return;
                    if(!same() || !WorkshopOrderBook.HasOwnedKit){expire();return;}
                    if(!available()){DealerCard(L("dealer_unavailable"));return;}
                    bool stripped=false;int yield=0;
                    item.ModifyTag(ModEntry.StateTag,tag=>{
                        if(tag.GetString()!=before) return;
                        stripped=d.Strip(tickets.Data,ref PlayerStore.Instance.playerCash,day,item.uniqueId,item.spritePath,before,discard,
                            s=>tag.SetString(s),out yield);
                        if(stripped) item.SetSprite(item.spriteAtlasPath,item.spritePath);
                    });
                    if(stripped){ModEntry.SyncLuxury(item);b.Handle.Close();}
                    DealerCard(stripped?L("tray_done",item.uniqueId,yield,tickets.Cash):L("dealer_unavailable"));
                },"strip").AddButton(L("kit_cancel"),()=>{if(page.Current(b)){b.Handle.Close();OpenDealer();}},"back").ShowBusiness(24);
            bool ready=available();
            b.Handle.Get("strip")?.SetInteractable(ready);
            if(!valid || !WorkshopOrderBook.HasOwnedKit){expire();return;}
            page.CheckShelf=owned=>{
                if(!owned || !same()){expire();return;}
                bool next=available();
                if(next==ready)return;
                ready=next;
                b.Handle.Get("strip")?.SetInteractable(ready);
            };
        }
    }
}
