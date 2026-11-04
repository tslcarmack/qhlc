using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;

namespace Qhlc.Core.Tests;

public class WeapBodyTableTests
{
    [Fact]
    [Trait("TraceId", "TEST-0009")]
    public void Sentinel_Cells()
    {
        var t = WeapBodyTable.Load(NtsPaths.ResolveAssetsRoot());
        Assert.Equal(1026, t.GetModel(15, 1));
        Assert.Equal(0, t.GetModel(1, 15));
        Assert.Equal(0, t.GetModel(41, 0));
    }
}
