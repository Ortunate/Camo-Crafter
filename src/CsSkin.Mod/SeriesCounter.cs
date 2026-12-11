using System;
using System.Collections.Generic;
using System.Linq;
using CsSkin.Core;

namespace CsSkin.Mod
{
    internal static partial class HandKit
    {
        private sealed partial class TicketCounter
        {
            public IEnumerable<RackPiece> Shelf()
            {
                var grid=WorkshopInventory.Main;
                if(grid==null)yield break;
                foreach(var item in grid.childItems)
                {
                    if(item==null || item.spritePath!=BoxCutterTreatment.SpriteName && item.spritePath!=StationPair.Mate) continue;
                    int id=item.GetUniqueID();
                    if(!LooseStock(item,grid,item.spritePath))continue;
                    yield return new RackPiece(id,item.spritePath,AsIs(item),ModEntry.Raw(item));
                }
            }
            public bool PrintReserved(RackPiece piece,Action commit)
            {
                var item=HeldItem(piece.Id,piece.Sprite);
                if(item==null || ModEntry.Raw(item)!=piece.Before)return false;
                bool printed=false;
                item.ModifyTag(ModEntry.StateTag,tag=>{
                    if((tag.GetString()??"")!=piece.Before)return;
                    tag.SetString(piece.After);
                    commit();printed=true;
                    item.SetSprite(item.spriteAtlasPath,item.spritePath);
                });
                return printed;
            }
            public void CollectSeries(StationSeries order)
            {
                var grid=WorkshopInventory.Main;
                var members=new GameItem[order.Pieces.Length];
                for(int i=0;i<members.Length;i++)
                {
                    var p=order.Pieces[i];var item=HeldItem(p.Id,p.Sprite);
                    if(item==null || ModEntry.Raw(item)!=p.After)return;
                    members[i]=item;
                }
                string record=Data[StationSeries.Key];
                WorkshopPickup.TransferLot(grid,members,Data,order.Booking,()=>{
                    for(int i=0;i<members.Length;i++)
                    {
                        var p=order.Pieces[i];
                        if(HeldItem(p.Id,p.Sprite)!=members[i] || ModEntry.Raw(members[i])!=p.After)return false;
                    }
                    return Open && Day==order.Due && (long)Cash+order.Gross<=int.MaxValue && Data[StationSeries.Key]==record;
                });
            }
        }

    }
}
