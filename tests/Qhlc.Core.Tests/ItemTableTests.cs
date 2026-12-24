using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;
using Qhlc.Core.Public;

namespace Qhlc.Core.Tests;

public class ItemTableTests
{
    [Fact]
    [Trait("TraceId", "TEST-0008")]
    public void Load_ShortKnife_MatchesKnownFields()
    {
        var root = NtsPaths.ResolveAssetsRoot();
        var rows = ItemTable.Load(root);
        Assert.True(ItemTable.TryGet(rows, 10002, out var knife));
        Assert.Equal("短刀", knife.Name);
        Assert.Equal(3, knife.EquipSlot);
        Assert.Equal(210, knife.Effect1Code);
        Assert.Equal(102, knife.Effect1Value);
        Assert.Equal(0, knife.RestrictionFlags);
        Assert.Equal(1013, knife.IconId);
        Assert.Equal(533444444, knife.Pack7);
        Assert.True(ItemTable.TryGet(rows, 10003, out var knife2));
        Assert.Equal(551444444, knife2.Pack7);
    }
}
