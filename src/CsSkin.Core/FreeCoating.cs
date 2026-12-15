namespace CsSkin.Core
{
    public static class FreeCoating
    {
        public static int Dose(string sprite) => sprite switch
        {
            BoxCutterTreatment.SpriteName or StationPair.Mate => BoxCutterTreatment.Dose,
            "crowbar" or "pipe" => 2 * BoxCutterTreatment.Dose,
            _ => 0
        };

        public static bool Supports(string atlas, string sprite) =>
            atlas == BoxCutterTreatment.Atlas && Dose(sprite) > 0;
    }
}
