using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CsSkin.Core;

namespace CsSkin.Mod
{
    // The item carries its seal through native inventory moves. The shop owns one account per seal.
    internal sealed class ShelfJar
    {
        internal const string Id="cs_skin_graded_teal_jar",Sprite="harbor_teal_stock_jar";
        private const string Seal="cs_skin_enamel_seal",Prefix="cs_skin:shelf_jar/",Sequence=Prefix+"next";
        internal readonly int Serial,Marks,Cost;
        internal readonly GameItem Item;
        private static Dictionary<string,string> Data=>PlayerStore.Instance.ModData();
        private string Key=>Prefix+Serial.ToString(CultureInfo.InvariantCulture);
        private ShelfJar(GameItem item,int serial,int marks,int cost){Item=item;Serial=serial;Marks=marks;Cost=cost;}
        internal static ShelfJar? Read(GameItem item)
        {
            if(!PlayerStore.HasInstance || item==null || item.identifier!=Id || item.unitCount!=1)return null;
            int serial=item.GetTagReadonly(Seal)?.GetInt()??0;
            if(serial<=0 || !Data.TryGetValue(Prefix+serial.ToString(CultureInfo.InvariantCulture),out var raw))return null;
            var fields=raw.Split('/');
            if(fields.Length!=2 || !int.TryParse(fields[0],out int marks) || !int.TryParse(fields[1],out int cost) ||
                marks<0 || marks>PaintDealer.JarCapacity || cost<0 || marks==0 && cost!=0)return null;
            return new ShelfJar(item,serial,marks,cost);
        }
        internal void Write(int marks,int cost)=>Data[Key]=FormattableString.Invariant($"{marks}/{cost}");
        internal int Portion(int marks)=>marks==Marks?Cost:Cost*marks/Marks;
        internal static GameItem Create()
        {
            var item=ItemDirectory.CreateEmptyItem(Id).SetSpriteAndShapeFromMod(ModEntry.Id,Sprite);
            item.name=MarketPanel.L("shelf_name");item.shortDescription=MarketPanel.L("shelf_desc");
            item.unitValue=0;item.mayStackItemFunc=(a,b)=>false;
            bool CanUse(GameItem i,GameInventory g,SlotMarker s)=>HandKit.ArtisanOpen && GeneralHelper.IsItemOwned(i);
            item.mayActivateSlotItemFunc=CanUse;item.canActivateSlotItemFunc=CanUse;
            item.onActivateSlotItemFunc=(i,g,s)=>{if(CanUse(i,g,s))HandKit.OpenJar(i);};
            return item;
        }
        internal static List<ShelfJar> Available()
        {
            var grid=WorkshopInventory.Main;
            if(grid==null || EmporiumEntry.Instance?.showcaseElement==null)return new List<ShelfJar>();
            var seen=new HashSet<int>();
            foreach(var item in EmporiumEntry.Instance.showcaseElement.childItems)
                if(Read(item) is ShelfJar displayed)seen.Add(displayed.Serial);
            var lots=new List<ShelfJar>();
            foreach(var item in grid.childItems)
                if(item.parentInventory==grid && Read(item) is ShelfJar lot && GeneralHelper.IsItemOwned(item) &&
                    item.MayRemove() && !item.isDebugMenu && !Transactions.IsQuoted(item) && seen.Add(lot.Serial))lots.Add(lot);
            return lots.OrderBy(l=>l.Serial).ToList();
        }
        internal static bool Pack(IStationCounter shop,ref int cash,ShelfJar? expectedEmpty)
        {
            if(WorkshopInventory.Main==null)return false;
            var bench=PaintDealer.Read(shop.Data);
            if(!bench.Enamel || bench.Reclaim<=0)return false;
            var batch=EnamelBatch.Read(shop);
            var empty=Available().FirstOrDefault(l=>l.Marks==0);
            if(empty?.Item!=expectedEmpty?.Item)return false;
            if(!Fill(empty,ref cash,bench.Reclaim,batch.Basis))return false;
            batch.Pack(shop,bench);return true;
        }
        internal static bool Fill(ShelfJar? empty,ref int cash,int marks,int cost)
        {
            if(empty==null)
            {
                int last=Data.TryGetValue(Sequence,out var raw)?int.Parse(raw,CultureInfo.InvariantCulture):0;
                if(cash<PaintDealer.Deposit || last==int.MaxValue)return false;
                var item=ModHelper.SpawnItem(Id);
                if(item==null || item.identifier!=Id)return false;
                int serial=last+1;
                item.ModifyTag(Seal,t=>t.Enable().SetInt(serial),false);
                ModHelper.SetItemOwnerShip(item,true);
                if(GraphUtils.TryAcceptAll(WorkshopInventory.Main,item,1)!=0)
                {
                    if(item.parentInventory==null)item.Destroy();
                    return false;
                }
                Data[Sequence]=serial.ToString(CultureInfo.InvariantCulture);
                empty=new ShelfJar(item,serial,0,0);cash-=PaintDealer.Deposit;
            }
            empty.Write(marks,cost);return true;
        }
        internal static bool ReturnShell(ShelfJar lot,ref int cash)
        {
            if(lot.Marks!=0 || cash>int.MaxValue-PaintDealer.Deposit ||
                !WorkshopInventory.Main.Expel(lot.Item))return false;
            Data.Remove(lot.Key);cash+=PaintDealer.Deposit;lot.Item.Destroy();return true;
        }
    }

    internal static partial class WorkshopVisitors
    {
        internal static int PackedDemand=>Number("packedRequest");
        internal static void SettlePacked(StoreClient buyer,int marks,int extra)
        {
            int paid=marks*EnamelBatch.MarkBid;
            buyer.ModBudget(-paid);Set("left",buyer.GetBudget());Set("packedRequest",PackedDemand-extra);
            Set("enamelMarks",Number("enamelMarks")+marks);Set("enamelPaid",Number("enamelPaid")+paid);
        }
    }

    internal static partial class HandKit
    {
        private sealed class PackedQuote
        {
            internal readonly List<(ShelfJar Lot,int Take,int Cost)> Lines=new List<(ShelfJar,int,int)>();
            internal readonly int Loose,Wallet;
            internal int Marks=>Lines.Sum(l=>l.Take);
            internal int Cost=>Lines.Sum(l=>l.Cost);
            internal int Gross=>Marks*EnamelBatch.MarkBid;
            private readonly int rate=WorkshopVisitors.BuyerRate;
            internal int Fee=>EnamelBatch.Fee(Gross,rate);
            internal PackedQuote(StoreClient? guest,List<ShelfJar> shelf)
            {
                Loose=PaintDealer.Read(tickets.Data).Demand(tickets.Day);
                Wallet=WorkshopVisitors.EnamelWallet(guest);
                int left=Math.Min(Wallet/EnamelBatch.MarkBid,Loose+WorkshopVisitors.PackedDemand);
                foreach(var lot in shelf)
                {
                    int take=Math.Min(left,lot.Marks);
                    if(take<=0)continue;
                    Lines.Add((lot,take,lot.Portion(take)));left-=take;
                }
            }
            internal bool Sell(StoreClient? guest)
            {
                if(guest==null || Marks==0 || (long)tickets.Cash+Gross-Fee>int.MaxValue)return false;
                var current=new PackedQuote(guest,ShelfJar.Available());
                if(rate!=current.rate || Wallet!=current.Wallet || Loose!=current.Loose ||
                    !Lines.Select(l=>(l.Lot.Item,l.Lot.Marks,l.Lot.Cost,l.Take)).SequenceEqual(
                    current.Lines.Select(l=>(l.Lot.Item,l.Lot.Marks,l.Lot.Cost,l.Take))))return false;
                foreach(var line in Lines)line.Lot.Write(line.Lot.Marks-line.Take,line.Lot.Cost-line.Cost);
                int ordinary=Math.Min(Loose,Marks);
                PaintDealer.Read(tickets.Data).UseLooseDemand(tickets.Data,tickets.Day,ordinary);
                WorkshopVisitors.SettlePacked(guest,Marks,Marks-ordinary);
                PlayerStore.Instance.playerCash+=Gross-Fee;
                EnamelBatch.Read(tickets).RecordPackedSale(tickets,Marks,Cost,rate);return true;
            }
        }
        private static void AddShelfControls(CustomUIBuilder b,StoreClient? guest,PaintDealer bench,
            Action<string,bool,Func<bool>,string> button)
        {
            var shelf=ShelfJar.Available();
            b.AddLabel(L("shelf_hint"));
            if(bench.Enamel)
            {
                var empty=shelf.FirstOrDefault(l=>l.Marks==0);
                int deposit=empty==null?PaintDealer.Deposit:0;
                button(L("shelf_pack",bench.Reclaim,deposit),tickets.Cash>=deposit,()=>ShelfJar.Pack(tickets,ref PlayerStore.Instance.playerCash,empty),"shelf_no_room");
            }
            if(shelf.Count==0)return;
            b.AddLabel(L("shelf_stock",shelf.Sum(l=>l.Marks),shelf.Sum(l=>l.Cost),shelf.Count*PaintDealer.Deposit));
            var quote=new PackedQuote(guest,shelf);
            if(quote.Marks<=0)return;
            b.AddLabel(L("shelf_quote",quote.Wallet,quote.Marks,quote.Gross,quote.Fee,quote.Cost,quote.Gross-quote.Fee-quote.Cost,
                shelf.Sum(l=>l.Marks)-quote.Marks));
            button(L("shelf_sell",quote.Marks,quote.Lines.Count),true,()=>quote.Sell(guest),"");
        }
        internal static void OpenJar(GameItem item)
        {
            var lot=ShelfJar.Read(item);
            if(lot==null || !ArtisanOpen)return;
            var b=BeginBusiness(26,"shelf_name",L("sheet_jar",lot.Serial,lot.Marks,PaintDealer.JarCapacity),L("sheet_jar_cost",lot.Cost,PaintDealer.Deposit),ShelfJar.Sprite);
            AddMixerReference(b,lot);
            bool eligible=ShelfJar.Available().Any(l=>l.Item==item);
            var bench=PaintDealer.Read(tickets.Data);
            int amount=bench.Jar && (bench.Reclaim==0 || bench.Enamel)?Math.Min(lot.Marks,PaintDealer.JarCapacity-bench.Reclaim):0;
            b.AddLabel(L(eligible?"shelf_manage":"shelf_displayed"));
            bool Live()=>BusinessWindow(26)==b.Handle && b.Handle.IsVisible && CounterFree() && ShelfJar.Available().Any(l=>
                l.Item==item && l.Marks==lot.Marks && l.Cost==lot.Cost);
            if(lot.Marks>0)
            {
                b.AddButton(L("shelf_unpack",amount),()=>{
                    if(!Live() || amount<=0)return;
                    int cost=lot.Portion(amount);
                    if(EnamelBatch.Read(tickets).Unpack(tickets,amount,cost))lot.Write(lot.Marks-amount,lot.Cost-cost);
                    OpenJar(item);
                });
                b.Last.SetInteractable(eligible && amount>0 && CounterFree());
            }
            else
            {
                b.AddButton(L("shelf_return",PaintDealer.Deposit),()=>{
                    if(Live() && ShelfJar.ReturnShell(lot,ref PlayerStore.Instance.playerCash)){b.Handle.Close();EnamelCard();}
                });b.Last.SetInteractable(eligible && CounterFree());
            }
            b.AddButton(L("enamel_title"),EnamelCard).AddButton(L("close"),b.Handle.Close,"workshop_close").ShowBusiness(26);
        }
    }
}
