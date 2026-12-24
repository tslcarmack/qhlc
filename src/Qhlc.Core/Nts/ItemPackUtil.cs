namespace Qhlc.Core.Nts;

/// <summary>判断物品的配色槽是否为空；配色数字不代表武器行列。</summary>
public static class ItemPackUtil
{
    public const int EmptySentinel = 444_444_444;

    public static bool IsEmpty(int pack) => pack == EmptySentinel;
}
