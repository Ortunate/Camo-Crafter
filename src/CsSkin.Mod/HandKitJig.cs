using System;
using CsSkin.Core;

namespace CsSkin.Mod
{
    internal static partial class HandKit
    {
        private static bool JigReady() => ArtisanOpen &&
            RegistrationJig.Unlocked(tickets.SampleBook);

        private static bool JigStock(GameItem item)
        {
            if (!Eligible(item)) return false;
            if (tickets.Record=="") return true;
            var ticket=WorkshopTicket.Read(tickets.Record);
            return ticket.Finished || ticket.ItemId!=item.uniqueId;
        }

        private static void OpenJig()
        {
            if (!JigReady()) {BusinessWindow(14)?.Close(); return; }
            var b=BeginBusiness(14,"jig_title",L("jig_pattern"),ShopCash(),BoxCutterTreatment.SpriteName,RegistrationJig.Proof());
            b.AddLabel(L("jig_pick"));
            bool visible=HasBusinessProof(14);
            int count=0;
            var items=WorkshopInventory.Main?.childItems;
            if (items!=null && visible) foreach(var item in items)
            {
                if (!JigStock(item)) continue;
                var chosen=item;
                b.AddButton(item.name+" #"+item.uniqueId,()=>JigCard(chosen));
                count++;
            }
            if (count==0) b.AddLabel(L(visible ? "kit_empty" : "kit_invalid"));
            b.AddButton(L("close"),b.Handle.Close,"workshop_close").ShowBusiness(14);
        }

        private static void JigReceipt(GameItem item,int day,PlayerStore store)
        {
            var receipt=BeginBusiness(14,"sheet_imprint",item.name+" #"+item.uniqueId,L("jig_pattern"),item.spritePath,ModEntry.State(item));
            HandKitStock.Read(Ledger(),out var spent);
            receipt.AddLabel(L("jig_done",day,store.playerCash,spent.Marks)).AddButton(L("close"),receipt.Handle.Close,"workshop_close").ShowBusiness(14);
        }
        private static void JigCard(GameItem item)
        {
            if (!JigReady() || !JigStock(item)) { OpenJig(); return; }
            int day=tickets.Day;
            string before=ModEntry.Raw(item);
            var store=PlayerStore.Instance;
            var data=store.ModData();
            var source=RenderHandler.LoadFromAtlas(item.spriteAtlasPath,item.spritePath);
            var b=BeginBusiness(14,"jig_title",item.name+" #"+item.uniqueId,L("jig_resources",BoxCutterTreatment.Dose,RegistrationJig.Supplies),BoxCutterTreatment.SpriteName,RegistrationJig.Proof());
            if (source==null) { b.AddLabel(L("kit_invalid")).AddButton(L("close"),b.Handle.Close,"workshop_close").ShowBusiness(14); return; }
            b.AddLabel(L("jig_proof",day,RegistrationJig.Supplies)).AddLabel(L("kit_before")).AddImage(source,128,32);
            bool valid=HasBusinessProof(14);
            bool active=RegistrationJig.Active(data,day,out bool owned);
            bool fresh() => JigReady() && store==PlayerStore.Instance && tickets.Open && day==tickets.Day &&
                JigStock(item) && ModEntry.Raw(item)==before;
            void Acquire(bool purchase)
            {
                if (fresh() && valid && HandKitStock.Read(Ledger(),out var funds) && funds.TryBook(day,out _) &&
                    store.playerCash>=(purchase ? RegistrationJig.Purchase : RegistrationJig.Rent)+RegistrationJig.Supplies)
                    RegistrationJig.Acquire(data,ref store.playerCash,day,purchase);
                JigCard(item);
            }
            HandKitStock.Read(Ledger(),out var stock);
            if (!active)
            {
                b.AddLabel(L("jig_terms",RegistrationJig.CycleEnd(day)))
                    .BeginRow().AddButton(L("jig_rent",RegistrationJig.Rent),()=>Acquire(false),"rent")
                    .AddButton(L("jig_buy",RegistrationJig.Purchase),()=>Acquire(true),"buy").End();
            }
            else b.AddLabel(L(owned ? "jig_owned" : "jig_until",RegistrationJig.CycleEnd(day)));
            b.AddLabel(L("jig_balance",store.playerCash,stock.Marks))
                .AddButton(L("jig_apply"),()=>{
                    if (!fresh()) { OpenJig(); return; }
                    bool printed=false;
                    item.ModifyTag(ModEntry.StateTag,tag=>{
                        printed=RegistrationJig.Print(data,ref store.playerCash,day,tag.GetString()??"",s=>tag.SetString(s));
                        if (printed) item.SetSprite(item.spriteAtlasPath,item.spritePath);
                    });
                    if (!printed) { JigCard(item); return; }
                    JigReceipt(item,day,store);
                },"print").AddButton(L("kit_cancel"),()=>{b.Handle.Close();OpenJig();},"back").ShowBusiness(14);
            bool ready=valid && tickets.Open && stock.TryBook(day,out _);
            b.Handle.Get("print")?.SetInteractable(ready && RegistrationJig.CanPrint(data,store.playerCash,day,out _));
            if (!active)
            {
                b.Handle.Get("rent")?.SetInteractable(ready && store.playerCash>=RegistrationJig.Rent+RegistrationJig.Supplies);
                b.Handle.Get("buy")?.SetInteractable(ready && store.playerCash>=RegistrationJig.Purchase+RegistrationJig.Supplies);
            }
        }
    }
}
