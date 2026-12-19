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
        // WeapBody 1039/1009 remapped into 002w for roam (source: partial)
        Assert.Equal(2015, k1.WeaponBlockId);
        Assert.Equal(2049, k2.WeaponBlockId);
        Assert.NotEqual(k1.WeaponBlockId, k2.WeaponBlockId);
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
        Assert.Equal(2015, hero.GetAppearanceLayers().WeaponBlockId);
        Assert.True(hero.TryEquip(10003, out _));
        Assert.Equal(2049, hero.GetAppearanceLayers().WeaponBlockId);
        Assert.Equal(0, hero.GetAppearanceLayers().NpcBlockId);
    }

    [Fact]
    [Trait("TraceId", "TEST-0010")]
    public void Enemy_equip_does_not_clear_npc_block()
    {
        var cat = LoadCatalog();
        var enemy = new NpcCharacter(
            10206, "bandit", 2000,
            new CharacterStats(100, 100, 50, 50, 10, 10, 10, 10, 0),
            cat, npcBlockId: 1156);
        Assert.True(enemy.TryEquip(10002, out _));
        var layers = enemy.GetAppearanceLayers();
        Assert.Equal(1156, layers.NpcBlockId);
        Assert.Equal(2015, layers.WeaponBlockId);
    }

    [Fact]
    [Trait("TraceId", "TEST-0009")]
    public void MapModelForPlayerRoam_NpcModels_LandIn002w()
    {
        Assert.Equal(2015, ItemAppearance.MapModelForPlayerRoam(1039));
        Assert.Equal(2049, ItemAppearance.MapModelForPlayerRoam(1009));
        Assert.Equal(2015, ItemAppearance.MapModelForPlayerRoam(2015));
        Assert.Equal(0, ItemAppearance.MapModelForPlayerRoam(0));
    }
}
