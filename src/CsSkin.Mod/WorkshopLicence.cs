using CsSkin.Core;

namespace CsSkin.Mod
{
    internal static partial class HandKit
    {
        internal const string ArtisanId="cs_skin_camo_crafter";
        internal const int LicencePrice=450;
        internal static bool ArtisanOpen=>HeatRuntime.Ready && PlayerStore.HasInstance &&
            ModHelper.IsNetworkUpgradeUnlocked(ArtisanId);

        internal static void RegisterArtisan()
        {
            ModHelper.AddNetworkUpgrade(ModEntry.Id,ArtisanId,LicencePrice,"",()=>L("wilde_name"),
                ()=>L("wilde_terms"),WorkshopOrderBook.LicencePurchased,iconKey:ModEntry.Id+":wilde_camo_crafter",
                subtitleLabel:()=>L("licence_subtitle"));
            SyncLicencePrice();
        }

        // The native registry adds missing definitions but retains the runtime copy in an old save.
        internal static void SyncLicencePrice()
        {
            var upgrade=ModHelper.GetNetworkUpgrade(ArtisanId);
            if(upgrade!=null && !upgrade.IsUnlocked())upgrade.cost=LicencePrice;
        }

        internal static bool HasOrderHistory=>tickets.Record.Length!=0 || tickets.SampleBook.Length!=0 ||
            tickets.Data.ContainsKey(StationPair.RecordKey) || tickets.Data.ContainsKey(StationSeries.Key) ||
            tickets.Data.ContainsKey(DepotBatch.Key) || tickets.Data.ContainsKey(ShopWindow.StockKey);

        internal static void OpenWilde(){Close();ModHelper.OpenWildNetwork();}
        internal static void LicenceNotice(CustomUIBuilder b)
        {
            b.AddLabel(L("licence_gate")).AddButton(L("wilde_open"),OpenWilde);
        }
    }
}
