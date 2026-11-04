using Qhlc.Core.Nts.Tables;

namespace Qhlc.Core.Nts;

/// <summary>Item.Dat pack slots; weapon matrix mapping is source: partial.</summary>
public static class ItemPackUtil
{
    public const int EmptySentinel = 444_444_444;

    public static bool IsEmpty(int pack) => pack == EmptySentinel;

    /// <summary>
    /// Nine-digit Pack7 heuristic: first two decimal digits are WeapBody (row, col).
    /// source: partial — validated only on seed knives 10002/10003.
    /// </summary>
    public static bool TryWeaponMatrixCoords(int pack7, out int row, out int col)
    {
        row = 0;
        col = 0;
        if (IsEmpty(pack7) || pack7 is < 100_000_000 or > 999_999_999)
            return false;

        row = pack7 / 100_000_000;
        col = pack7 / 10_000_000 % 10;
        if ((uint)row >= WeapBodyTable.Dim || (uint)col >= WeapBodyTable.Dim)
            return false;

        return true;
    }
}
