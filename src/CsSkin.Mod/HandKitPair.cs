using System;
using CsSkin.Core;

namespace CsSkin.Mod
{
    internal static partial class HandKit
    {
        private static void ChoosePair(int? cutter)
        {
            if(!JigReady() || !WorkshopTicket.Available(tickets)) { ShowTickets(); return; }
            var b=BeginBusiness(15,"sheet_pick_pair",L(cutter.HasValue?"series_knife":"series_cutter"),cutter.HasValue?L("sheet_chosen",cutter.Value):L("sheet_pick_first"),cutter.HasValue?StationPair.Mate:BoxCutterTreatment.SpriteName);
            string sprite=cutter.HasValue?StationPair.Mate:BoxCutterTreatment.SpriteName;
            int found=0;
            var list=WorkshopInventory.Main?.childItems;
            if(list!=null) foreach(var item in list)
            {
                if(item==null || item.spritePath!=sprite) continue;
                int id=item.GetUniqueID();
                string? raw=tickets.PairItem(id,sprite);
                var state=ItemSkinState.Decode(raw??"");
                if(raw==null || raw!="" && state?.SkinId!="" && state?.RegisterBars!=true) continue;
                var offer=cutter.HasValue?StationPair.PublishedQuote(tickets,cutter.Value,id,true,NetworkRate):null;
                if(cutter.HasValue && offer==null) continue;
                found++;
                b.AddButton(item.name+" #"+id+"\n"+L(state?.RegisterBars==true?"jig_pattern":"kit_before"),()=>{
                    if(offer!=null) PairOffer(offer); else ChoosePair(id);
                },"choice_"+id);
            }
            if(found==0) b.AddLabel(L("pair_empty"));
            b.AddButton(L("kit_cancel"),()=>{b.Handle.Close();ShowTickets();},"back").ShowBusiness(15);
        }
        private static bool PairImages(CustomUIBuilder b,StationPair p)
        {
            b.BeginRow();
            bool a=AddSampleImage(b,BoxCutterTreatment.SpriteName,p.Left,L("pair_cutter",p.Cutter,WearCalculator.Format(p.Left.WearUnits)),3);
            bool k=AddSampleImage(b,StationPair.Mate,p.Right,L("pair_knife",p.Knife,WearCalculator.Format(p.Right.WearUnits)),3);
            b.End();
            return a && k;
        }
        private static bool PairSpecimen(CustomUIBuilder b,string name,ItemSkinState state,string id,System.Collections.Generic.List<string> retained)
        {
            var source=RenderHandler.LoadFromAtlas(BoxCutterTreatment.Atlas,name);
            if(source==null)return false;
            var sprite=SpriteRenderer.Preview(null,source,state,out var key,name);
            if(key.Length==0)return false;
            retained.Add(key);
            b.AddImage(sprite,source.rect.width*2,source.rect.height*2,id);
            return true;
        }
        private static void PairOffer(StationPair p)
        {
            if(!JigReady() || StationPair.PublishedQuote(tickets,p.Cutter,p.Knife,p.Right.WearUnits==3900,NetworkRate)?.Encode()!=p.Encode()) { ShowTickets(); return; }
            var b=collectorQuote.Open("pair_title",556,454);
            bool visible=PairSpecimen(b,BoxCutterTreatment.SpriteName,p.Left,"left",collectorQuote.Pins) & PairSpecimen(b,StationPair.Mate,p.Right,"right",collectorQuote.Pins);
            b.AddLabel(L("pair_setup",p.Fee,p.Marks,p.Sessions),"heading").AddLabel(L("pair_due",p.Due),"day")
                .AddLabel(L("pair_cutter",p.Cutter,WearCalculator.Format(p.Left.WearUnits)),"cutter")
                .AddLabel(L("pair_knife",p.Knife,WearCalculator.Format(p.Right.WearUnits)),"knife")
                .AddLabel(L("pair_remit",p.Gross,p.NetworkFee,p.Gross-p.NetworkFee),"settle")
                .BeginScroll(150);
            b.AddLabel(FeeLine(p.Gross,p.FeeBase,p.NetworkRate,p.CutterBasis+p.KnifeBasis+p.Marks*5/2+p.Fee));
            DailyVisit.Describe(b,p.Day,p.Due,p.Gross);
            foreach(string line in p.ConfirmationLines(L,AsIs(TicketCounter.Find(p.Cutter)),AsIs(TicketCounter.Find(p.Knife,StationPair.Mate))))
                b.AddLabel(line);
            foreach(var part in new[]{TicketCounter.Find(p.Cutter),TicketCounter.Find(p.Knife,StationPair.Mate)})
            {
                if(part==null || !ArtisanOpen) continue;
                var bid=ShopWindow.Quote(tickets,part.uniqueId,part.spritePath,AsIs(part));
                if(bid!=null) b.AddButton(L("pair_broker",part.uniqueId,bid.Floor),()=>WindowOffer(bid));
            }
            if(p.MakeKnife)
                b.AddButton(L(p.Right.WearUnits==3900?"pair_polish":"pair_rub"),()=>{
                    var other=StationPair.PublishedQuote(tickets,p.Cutter,p.Knife,p.Right.WearUnits!=3900,NetworkRate);
                    if(other==null) ShowTickets(); else PairOffer(other);
                });
            bool access=p.Sessions==0 || RegistrationJig.Active(tickets.Data,p.Day+p.Sessions-1,out _) && RegistrationJig.Active(tickets.Data,p.Day,out _);
            bool affordable(int price)=>HandKitStock.Read(tickets.Tin,out var stock) &&
                stock.TryReserve(p.Day,p.Sessions,p.Marks,out _) && tickets.Cash>=p.Fee+price;
            if(!access)
            {
                b.AddLabel(L("jig_terms",RegistrationJig.CycleEnd(p.Day)));
                void Acquire(bool buy)
                {
                    if(visible && affordable(buy?RegistrationJig.Purchase:RegistrationJig.Rent) && JigReady() &&
                        StationPair.PublishedQuote(tickets,p.Cutter,p.Knife,p.Right.WearUnits==3900,NetworkRate)?.Encode()==p.Encode())
                        RegistrationJig.Acquire(tickets.Data,ref PlayerStore.Instance.playerCash,p.Day,buy);
                    PairOffer(p);
                }
                if(!RegistrationJig.Active(tickets.Data,p.Day,out _))
                {
                    b.BeginRow();
                    if(RegistrationJig.CycleEnd(p.Day)>=p.Day+p.Sessions-1)
                        b.AddButton(L("jig_rent",RegistrationJig.Rent),()=>Acquire(false),"rent");
                    b.AddButton(L("jig_buy",RegistrationJig.Purchase),()=>Acquire(true),"buy").End();
                }
                else b.AddLabel(L("pair_short_lease"));
            }
            if(!p.CanFund(tickets,out _)) b.AddLabel(L("pair_short"));
            b.End().AddButton(L("pair_confirm"),()=>TicketAction(()=>{
                if(!p.Confirm(tickets,ref PlayerStore.Instance.playerCash)) throw new InvalidOperationException("Pair reservation changed.");
                b.Handle.Close();
            }),"sign").AddButton(L("kit_cancel"),()=>{b.Handle.Close();ShowTickets();},"back");
            FinishDesk(b,"pair");
            b.Handle.Get("sign")?.SetInteractable(visible && p.CanFund(tickets,out _) && DailyVisit.CanOffer(p.Day,p.Due,p.Gross));
            b.Handle.Get("rent")?.SetInteractable(visible && affordable(RegistrationJig.Rent));
            b.Handle.Get("buy")?.SetInteractable(visible && affordable(RegistrationJig.Purchase));
        }
        private static void PairStatus(StationPair p)
        {
            var b=BeginBusiness(17,"sheet_pair_record","#"+p.Cutter+"  /  #"+p.Knife,L(p.Step==PairStep.Paid?"sheet_shop_received":p.Step==PairStep.Returned?"sheet_zero":"sheet_due",p.Step==PairStep.Paid?p.Gross-p.NetworkFee:p.Gross,p.Due),StationPair.Mate,p.Right);
            PairImages(b,p);
            DailyVisit.ShowReceipt(b,"pair",p.Day);
            if(p.Step==PairStep.Paid) b.AddLabel(FeeLine(p.Gross,p.FeeBase,p.NetworkRate,p.CutterBasis+p.KnifeBasis+p.Fee+p.Marks*5/2)).AddLabel(L("pair_paid",p.Gross,p.Wallet-p.Gross,p.Cutter,p.Knife));
            else if(p.Step==PairStep.Returned) b.AddLabel(L("pair_returned",p.Cutter,p.Knife));
            else b.AddLabel(L("pair_pending",p.Due,p.Gross,p.Cutter,p.Knife))
                .AddButton(L("jobs_retry"),ShowTickets)
                .AddButton(L("jobs_withdraw"),()=>TicketAction(()=>p.Withdraw(tickets)));
            b.AddButton(L("close"),b.Handle.Close,"workshop_close").ShowBusiness(17);
        }
        private static void PairBook(int index)
        {
            if(!tickets.Data.TryGetValue(StationPair.BookKey,out string rows)) { OpenSampleBook(); return; }
            var pages=rows.Split(';');
            index=index<0?pages.Length-1:Math.Min(index,pages.Length-1);
            var p=StationPair.Read(pages[index]);
            var b=pairAlbum.Open("pair_book",510,378);
            b.AddLabel(L("sheet_leaf",index+1,pages.Length),"day").AddLabel(L("sheet_signed",p.Day),"signed")
                .AddLabel(L("pair_cutter",p.Cutter,WearCalculator.Format(p.Left.WearUnits)),"left_label")
                .AddLabel(L("pair_knife",p.Knife,WearCalculator.Format(p.Right.WearUnits)),"right_label");
            PairSpecimen(b,BoxCutterTreatment.SpriteName,p.Left,"left",pairAlbum.Pins);
            PairSpecimen(b,StationPair.Mate,p.Right,"right",pairAlbum.Pins);
            b.AddLabel(L("sheet_pair_paid",p.Gross,p.Wallet-p.Gross),"settled");
            PinButton(b,p.Encode());
            b.AddButton(L("sample_older"),()=>PairBook(index-1),"prev");b.Last.SetInteractable(index>0);
            b.AddButton(L("sample_newer"),()=>PairBook(index+1),"next");b.Last.SetInteractable(index+1<pages.Length);
            b.AddButton(L("sample_book"),()=>OpenSampleBook(),"pair");
            FinishDesk(b,"pairalbum");
        }
    }
}
