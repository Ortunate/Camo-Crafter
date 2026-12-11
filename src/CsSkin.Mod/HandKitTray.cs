using System.Linq;
using CsSkin.Core;

namespace CsSkin.Mod
{
    internal static partial class HandKit
    {
        private static void TrayCard(GameItem item,bool discard)
        {
            if(!ArtisanOpen || !FinishedStock().Contains(item)){OpenDealer();return;}
            int day=tickets.Day,max=PaintDealer.Maximum(item.spritePath);
            string before=ModEntry.Raw(item);
            var state=ItemSkinState.Decode(before)!;
            var d=PaintDealer.Read(tickets.Data);
            var b=BeginBusiness(24,"sheet_strip",item.name+" #"+item.uniqueId,L("sheet_strip_cost",PaintDealer.TrayFee,max),item.spritePath,state,item.spriteAtlasPath);
            var source=RenderHandler.LoadFromAtlas(item.spriteAtlasPath,item.spritePath);
            bool valid=HasBusinessProof(24);
            if(source!=null)b.AddLabel(L("tray_bare")).AddImage(source,source.rect.width*2,source.rect.height*2);
            b.AddLabel(L("tray_terms",day,max,d.Jar?PaintDealer.JarCapacity-d.Reclaim:0))
                .AddLabel(L("tray_quote",AsIs(item)));
            if(!d.Fits(state,max)) b.AddLabel(L("tray_full"));
            if(discard) b.AddLabel(L("tray_disposal",max));
            b.AddButton(L(discard?"tray_keep":"tray_discard"),()=>TrayCard(item,!discard))
                .AddButton(L("tray_strip"),()=>{
                    if(!valid || !CounterFree() || WorkshopTicket.HoldsDailyBench(tickets) || day!=tickets.Day || !FinishedStock().Contains(item) || ModEntry.Raw(item)!=before)
                    {DealerCard(L("dealer_unavailable"));return;}
                    bool stripped=false;int yield=0;
                    item.ModifyTag(ModEntry.StateTag,tag=>{
                        if(tag.GetString()!=before) return;
                        stripped=d.Strip(tickets.Data,ref PlayerStore.Instance.playerCash,day,item.uniqueId,item.spritePath,before,discard,
                            s=>tag.SetString(s),out yield);
                        if(stripped) item.SetSprite(item.spriteAtlasPath,item.spritePath);
                    });
                    if(stripped){ModEntry.SyncLuxury(item);b.Handle.Close();}
                    DealerCard(stripped?L("tray_done",item.uniqueId,yield,tickets.Cash):L("dealer_unavailable"));
                },"strip").AddButton(L("kit_cancel"),()=>{b.Handle.Close();OpenDealer();},"back").ShowBusiness(24);
            b.Handle.Get("strip")?.SetInteractable(valid && source!=null && CounterFree() && !WorkshopTicket.HoldsDailyBench(tickets) && tickets.Cash>=PaintDealer.TrayFee &&
                (discard || d.Fits(state,max)) && HandKitStock.Read(tickets.Tin,out var tin) && tin.TryReserve(day,1,0,out _));
        }
    }
}
