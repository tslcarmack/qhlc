namespace Qhlc.Combat.Public;

/// <summary>双方共用的逻辑阵型。阵位从零开始，每方两排，每排五人。</summary>
public static class BattleFormation
{
    public const int Rows = 2;
    public const int Columns = 5;
    public const int Capacity = Rows * Columns;

    public static (int Row, int Column) Cell(int slot)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(slot);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(slot, Capacity);
        return (slot / Columns, slot % Columns);
    }
}
