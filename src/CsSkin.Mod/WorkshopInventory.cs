namespace CsSkin.Mod
{
    internal static class WorkshopInventory
    {
        // The native shop saves this grid in mainInvJSON. PlayerStore.gridInv is a separate grid.
        internal static GameGridInventory Main => EmporiumEntry.Instance.invElement;
    }
}
