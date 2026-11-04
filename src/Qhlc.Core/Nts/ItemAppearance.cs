using Qhlc.Core.Nts.Tables;

namespace Qhlc.Core.Nts;

/// <summary>Resolves equip appearance fields from Item.Dat packs (source: partial).</summary>
public static class ItemAppearance
{
    public static int ResolveWeaponBlock(int pack7, WeapBodyTable table)
    {
        if (!ItemPackUtil.TryWeaponMatrixCoords(pack7, out var row, out var col))
            return 0;
        return table.GetModel(row, col);
    }
}
