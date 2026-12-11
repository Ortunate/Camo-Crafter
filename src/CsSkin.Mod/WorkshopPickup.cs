using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using CsSkin.Core;
using HarmonyLib;

namespace CsSkin.Mod
{
    // Bind proof to the actual list removal inside this specific call to native grid.Expel.
    // A nested expulsion by an ordinary sale or another inventory cannot claim this order.
    [HarmonyPatch(typeof(GameGridInventory), nameof(GameGridInventory.Expel))]
    internal sealed class WorkshopPickup
    {
        [ThreadStatic] private static WorkshopPickup? active;
        private readonly GameGridInventory grid;
        private readonly GameItem[] lot;
        private readonly Dictionary<string,string> data;
        private readonly string order;
        private readonly Func<bool>? ready;
        private int expected;
        private bool claimed;
        private static bool installed;
        internal static bool Entering(GameGridInventory grid,GameItem item) =>
            active!=null && !active.claimed && ReferenceEquals(grid,active.grid) && ReferenceEquals(item,active.lot[active.expected]);

        private WorkshopPickup(GameGridInventory grid,GameItem[] lot,Dictionary<string,string> data,string order,Func<bool>? ready)
        { this.grid=grid;this.lot=lot;this.data=data;this.order=order;this.ready=ready; }

        internal static void Transfer(GameGridInventory grid, GameItem item, Dictionary<string,string> data, string order)
            => Transfer(grid,item,data,order,null,null);

        internal static void Transfer(GameGridInventory grid,GameItem item,Dictionary<string,string> data,string order,GameItem? mate,Func<bool>? ready)
            => TransferLot(grid,mate==null?new[]{item}:new[]{item,mate},data,order,ready);

        internal static void TransferLot(GameGridInventory grid,GameItem[] lot,Dictionary<string,string> data,string order,Func<bool>? ready)
        {
            if(active!=null || !installed || lot.Length<1 || lot.Length>3 || WorkshopReceipts.Delivered(data,order)) return;
            WorkshopReceipts.ReserveDeliverySlot(data,order);
            active=new WorkshopPickup(grid,lot,data,order,ready);
            try {grid.Expel(lot[0]);}
            finally
            {
                active=null;
                if(WorkshopReceipts.Delivered(data,order))
                    foreach(var member in lot) if(member.parentInventory==null) member.Destroy();
            }
        }

        private static WorkshopPickup? Claim(GameGridInventory grid,GameItem item)
        {
            if(!Entering(grid,item)) return null;
            active!.claimed=true;
            return active;
        }

        private static bool Remove(List<GameItem> items,GameItem item,WorkshopPickup? p)
        {
            if(p==null) return items.Remove(item);
            int index=p.expected;
            if(index+1==p.lot.Length)
                return (p.ready==null || p.ready()) && WorkshopReceipts.RemoveLot(p.data,p.order,items,p.lot);
            // Run every native pre-removal callback before committing the identities together.
            p.expected=index+1;p.claimed=false;
            try {p.grid.Expel(p.lot[index+1]);}
            catch(Exception ex) when(WorkshopReceipts.Delivered(p.data,p.order))
            {ModEntry.Warning("Lot collection observer: "+ex.Message);}
            finally {p.expected=index;p.claimed=true;}
            return WorkshopReceipts.Delivered(p.data,p.order);
        }
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
        {
            var code = instructions.ToList();
            var remove = AccessTools.Method(typeof(List<GameItem>), nameof(List<GameItem>.Remove));
            if (code.Count(i => i.Calls(remove)) != 1) throw new InvalidOperationException("Unknown grid expulsion layout.");
            var claim = generator.DeclareLocal(typeof(WorkshopPickup));
            yield return new CodeInstruction(OpCodes.Ldarg_0);
            yield return new CodeInstruction(OpCodes.Ldarg_1);
            yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(WorkshopPickup), nameof(Claim)));
            yield return new CodeInstruction(OpCodes.Stloc, claim);
            foreach (var ins in code)
            {
                if (ins.Calls(remove))
                {
                    ins.opcode = OpCodes.Ldloc;
                    ins.operand = claim;
                    yield return ins;
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(WorkshopPickup), nameof(Remove)));
                }
                else yield return ins;
            }
            installed = true;
        }
    }
}
