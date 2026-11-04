using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;
using Qhlc.Inventory.Public;
using Qhlc.Player.Public;

namespace Qhlc.Core.Tests;

public class AppearanceLayersTests
{
    private static ItemEquipCatalog LoadCatalog()
    {
        var root = NtsPaths.ResolveAssetsRoot();
        return new ItemEquipCatalog(ItemTable.Load(root), WeapBodyTable.Load(root));
    }

    [Fact]
    [Trait("TraceId", "TEST-0009")]
    public void Catalog_ShortKnives_ResolveWeaponBlockIds()
    {
        var cat = LoadCatalog();
        Assert.True(cat.TryGet(10002, out var k1));
        Assert.True(cat.TryGet(10003, out var k2));
        Assert.Equal(1039, k1.WeaponBlockId);
        Assert.Equal(1009, k2.WeaponBlockId);
    }

    [Fact]
    [Trait("TraceId", "TEST-0009")]
    public void Character_EquipWeapon_UpdatesAppearanceLayers()
    {
        var cat = LoadCatalog();
        var hero = new PlayerCharacter(
            1, "t", 2000, new CharacterStats(100, 100, 50, 50, 10, 10, 10, 10, 0), cat);
        Assert.Equal(0, hero.GetAppearanceLayers().WeaponBlockId);
        Assert.True(hero.TryEquip(10002, out _));
        Assert.Equal(1039, hero.GetAppearanceLayers().WeaponBlockId);
        Assert.True(hero.TryEquip(10003, out _));
        Assert.Equal(1009, hero.GetAppearanceLayers().WeaponBlockId);
    }
}
