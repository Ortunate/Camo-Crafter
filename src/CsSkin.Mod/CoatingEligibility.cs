using CsSkin.Core;

namespace CsSkin.Mod
{
    internal static class CoatingEligibility
    {
        // Armor is intentionally unsupported until its official tags, sources and
        // price/pool rules exist. Add the adapter here, without changing save enums.
        internal static CoatingCategory Category(GameItem item)
        {
            if(item==null || !item.IsTag(TypeHelper.WEAPON))return CoatingCategory.Unsupported;
            return item.IsTag(TypeHelper.MELEE_WEAPON)?CoatingCategory.Melee:
                item.IsTag(TypeHelper.FIREARM)?CoatingCategory.Firearm:CoatingCategory.OtherWeapon;
        }
        internal static bool TryPool(GameItem item,out Pool pool)
        {
            switch(Category(item))
            {
                case CoatingCategory.Melee:pool=Pool.Melee;return true;
                case CoatingCategory.Firearm:pool=Pool.Firearm;return true;
                case CoatingCategory.OtherWeapon:pool=Pool.Other;return true;
                default:pool=default;return false;
            }
        }
    }
}
