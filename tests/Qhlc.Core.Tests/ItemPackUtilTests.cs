using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;

namespace Qhlc.Core.Tests;

public class ItemPackUtilTests
{
    [Fact]
    [Trait("TraceId", "TEST-0009")]
    public void ShortKnives_Pack7_MapsDistinctModels()
    {
        Assert.True(ItemPackUtil.TryWeaponMatrixCoords(533444444, out var r1, out var c1));
        Assert.True(ItemPackUtil.TryWeaponMatrixCoords(551444444, out var r2, out var c2));
        Assert.Equal((5, 3), (r1, c1));
        Assert.Equal((5, 5), (r2, c2));
        var wb = WeapBodyTable.Load(NtsPaths.ResolveAssetsRoot());
        Assert.Equal(1039, wb.GetModel(r1, c1));
        Assert.Equal(1009, wb.GetModel(r2, c2));
        Assert.NotEqual(1039, 1009);
    }
}
