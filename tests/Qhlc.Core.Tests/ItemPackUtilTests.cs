using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;

namespace Qhlc.Core.Tests;

public class ItemPackUtilTests
{
    [Fact]
    [Trait("TraceId", "TEST-0009")]
    public void SameWeaponShapeCanHaveDifferentColors()
    {
        var items = NtsTemplates.Default.Items;
        var knife = items.Single(r => r.Id == 10002);
        var yellow = items.Single(r => r.Id == 10003);
        Assert.False(ItemPackUtil.IsEmpty(knife.Pack7));
        Assert.NotEqual(knife.Pack7, yellow.Pack7);
        Assert.Equal(2000, ItemAppearance.PlayerWeapon(knife, false));
        Assert.Equal(2000, ItemAppearance.PlayerWeapon(yellow, false));
        Assert.Equal(3000, ItemAppearance.PlayerWeapon(yellow, true));
        Assert.Equal(0, ItemAppearance.PlayerWeapon(knife with { AppearanceA = 1000 }, false));
    }
}
