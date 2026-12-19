using System;
using CsSkin.Core;
using UnityEngine;

namespace CsSkin.Mod
{
    internal static partial class HandKit
    {
        private static void Select(GameItem item,bool stripe=false)
        {
            if(!FreeEligible(item)){Open();return;}
            TreatmentPreview(item,stripe);
        }

        private static void TreatmentPreview(GameItem item,bool stripe)
        {
            var session=FreeOrder(item);
            var data=tickets.Data;
            int day=tickets.Day,id=item.uniqueId;
            string sprite=item.spritePath,raw=ModEntry.Raw(item);
            var b=treatment.Open("proof_title",512,344);
            var source=RenderHandler.LoadFromAtlas(item.spriteAtlasPath,item.spritePath);
            var state=session.Preview(stripe);
            bool visible=TreatmentImages(b,item,source,state);
            string ledger=Ledger();
            bool stockValid=HandKitStock.Read(ledger,out var stock);
            string terms=L("proof_cost",session.Dose,WearCalculator.Format(state.WearUnits));
            b.AddLabel(item.name+" #"+item.uniqueId,"piece")
                .AddLabel(L("skin_harbor_teal"),"color")
                .AddLabel(L("kit_before"),"before").AddLabel(L(stripe?"kit_stripe":"kit_full"),"after")
                .AddLabel(stockValid?L("proof_reserve",stock.Marks,BoxCutterTreatment.TinCapacity):L("kit_invalid"),"reserve")
                .AddLabel(terms,"status");
            bool expired=false,available=false;
            bool current()=>!expired && treatment.Current(b);
            bool matches()=>ArtisanOpen && ReferenceEquals(data,tickets.Data) && day==tickets.Day &&
                benchSelection==id && item.uniqueId==id && item.spritePath==sprite && ModEntry.Raw(item)==raw && FreeEligible(item);
            void change()
            {
                if(!current())return;
                if(matches() && WorkshopOrderBook.HasOwnedKit)Select(item,!stripe);
                else expire("kit_changed");
            }
            b.AddButton(L(stripe?"proof_unmask":"kit_clip"),change,"mask");
            void expire(string key)
            {
                session.Cancel();
                expired=true;
                treatment.CheckShelf=null;
                b.Handle.Get("status")?.SetText(L(key));
                b.Handle.Get("apply")?.SetInteractable(false);
                b.Handle.Get("mask")?.SetInteractable(false);
            }
            void updateStock()
            {
                ledger=Ledger();
                if(!HandKitStock.Read(ledger,out var next)){expire("kit_invalid");return;}
                available=next.TryReserve(day,1,session.Dose,out _);
                b.Handle.Get("reserve")?.SetText(L("proof_reserve",next.Marks,BoxCutterTreatment.TinCapacity));
                b.Handle.Get("status")?.SetText(available?terms:L("kit_unavailable",session.Dose));
                b.Handle.Get("apply")?.SetInteractable(available);
            }
            void apply()
            {
                if(!current() || !available)return;
                try
                {
                    if(benchSelection!=id){expire("kit_changed");return;}
                    var outcome=session.Confirm(stripe);
                    if(outcome==HandKitResult.Applied){HandReceipt(item);RefreshBusinessDesks();return;}
                    if(outcome==HandKitResult.Changed)expire("kit_changed");
                    else updateStock();
                }
                catch(Exception ex){ModEntry.Warning("Hand kit confirmation: "+ex.Message);if(current())expire("kit_changed");}
            }
            b.AddButton(L("kit_apply"),apply,"apply").AddButton(L("kit_cancel"),b.Handle.Close,"cancel");
            FinishDesk(b,"proof");
            treatment.CheckShelf=owned=>{
                if(!owned || !matches()){expire("kit_changed");return;}
                if(ledger!=Ledger())updateStock();
            };
            if(!visible || !stockValid)expire("kit_invalid");
            else if(!FreeEligible(item))expire("kit_changed");
            else updateStock();
        }

        private static bool TreatmentImages(CustomUIBuilder b,GameItem item,Sprite source,ItemSkinState state)
        {
            if(source==null || !FreeCoating.Supports(item.spriteAtlasPath,item.spritePath))return false;
            int width=(int)source.rect.width,height=(int)source.rect.height;
            if(item.spritePath=="crowbar"
                ? width!=CrowbarSurface.Width || height!=CrowbarSurface.Height
                : MeleeSurface.Find(item.spritePath,item.spriteAtlasPath,width,height)==null)return false;
            b.AddImage(source,192,48,"original");
            var result=SpriteRenderer.Preview(item,source,state,out var key);
            if(key.Length==0)return false;
            treatment.Pins.Add(key);
            b.AddImage(result,192,48,"finished");return true;
        }

        private static void HandReceipt(GameItem item)
        {
            var saved=ModEntry.State(item);
            if(saved==null || !HandKitStock.Read(Ledger(),out var stock))return;
            var b=treatment.Open("proof_receipt",512,344);
            TreatmentImages(b,item,RenderHandler.LoadFromAtlas(item.spriteAtlasPath,item.spritePath),saved);
            b.AddLabel(item.name+" #"+item.uniqueId,"piece").AddLabel(L("skin_harbor_teal"),"color")
                .AddLabel(L("kit_before"),"before").AddLabel(L(saved.KeepStripe?"kit_stripe":"kit_full"),"after")
                .AddLabel(L("proof_reserve",stock.Marks,BoxCutterTreatment.TinCapacity),"reserve")
                .AddLabel(L("kit_receipt",L(saved.KeepStripe?"kit_stripe":"kit_full"),stock.Marks,FreeCoating.Dose(item.spritePath)),"status")
                .AddButton(L("close"),b.Handle.Close,"cancel");
            FinishDesk(b,"proof");
        }
    }
}
