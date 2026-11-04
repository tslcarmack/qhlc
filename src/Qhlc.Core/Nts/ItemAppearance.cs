using Qhlc.Core.Nts.Tables;

namespace Qhlc.Core.Nts;

/// <summary>Resolves equip appearance fields from Item.Dat packs (source: partial).</summary>
public static class ItemAppearance
{
    /// <summary>Player-family <c>002w</c> block span (tsdocs §03.4).</summary>
    public const int PlayerWeaponBlockBase = 2000;
    public const int PlayerWeaponBlockCount = 64;

    public static int ResolveWeaponBlock(int pack7, WeapBodyTable table)
    {
        if (!ItemPackUtil.TryWeaponMatrixCoords(pack7, out var row, out var col))
            return 0;
        var model = table.GetModel(row, col);
        return MapModelForPlayerRoam(model);
    }

    /// <summary>
    /// WeapBody often returns <c>001w</c> NPC models (1000..1188) that only have combat
    /// sequences. Player roam uses walk/stand slots present on <c>002w</c> — remap into
    /// that span so equip swaps are visible (source: partial).
    /// </summary>
    public static int MapModelForPlayerRoam(int weapBodyModel)
    {
        if (weapBodyModel <= 0)
            return 0;
        if (weapBodyModel >= PlayerWeaponBlockBase
            && weapBodyModel < PlayerWeaponBlockBase + PlayerWeaponBlockCount)
            return weapBodyModel;
        return PlayerWeaponBlockBase + (weapBodyModel % PlayerWeaponBlockCount);
    }
}
