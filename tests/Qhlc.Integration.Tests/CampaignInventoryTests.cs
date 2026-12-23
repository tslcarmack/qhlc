using System.Text.Json;
using Qhlc.Inventory.Public;
using Qhlc.Player.Public;
using Qhlc.Save.Public;

namespace Qhlc.Integration.Tests;

/// <summary>验证剧情行囊的库存守恒、预览隔离与存档升级。</summary>
[Trait("TraceId", "TEST-0016")]
public sealed class CampaignInventoryTests
{
    private readonly StubEquipCatalog _catalog = new();
    private PlayerCharacter Hero() => new(1, "子衡", 2000, new HeroGrowth(HeroElement.Wind), _catalog);
    private static Medicine Powder => Medicine.All.First(m => m.Hp > 0);

    [Fact]
    public void RecoveryClampsAndConsumesOnlyWhenEffective()
    {
        var hero = Hero();
        var bag = new PlayerInventory([Powder.Id]);
        var max = hero.EffectiveStats().MaxHp;
        Assert.Equal(default, hero.UseMedicine(bag, Powder.Id));
        hero.SetCurrentVitals(0, 5);
        Assert.Equal(default, hero.UseMedicine(bag, Powder.Id));
        hero.SetCurrentVitals(max - 7, 5);
        Assert.Equal(new Recovery(7, 0), Powder.Preview(bag, max - 7, max, 5, 60));
        Assert.Equal(1, bag.CountOf(Powder.Id));
        Assert.Equal(new Recovery(7, 0), hero.UseMedicine(bag, Powder.Id));
        Assert.Equal(max, hero.EffectiveStats().Hp);
        Assert.Empty(bag.Entries);
        hero.SetCurrentVitals(1, 5);
        Assert.Equal(default, hero.UseMedicine(bag, Powder.Id));
        Assert.Equal(1, hero.EffectiveStats().Hp);
    }

    [Fact]
    public void GearPreviewIsPureAndSwapConservesInventory()
    {
        var hero = Hero();
        var bag = new PlayerInventory([9001]);
        Assert.True(hero.TryEquip(9000, out _));
        Assert.True(_catalog.TryGet(9001, out var newItem));
        var before = hero.EffectiveStats();
        Assert.Equal(20, EquipSwap.Compare(hero, _catalog, newItem).Attack);
        Assert.Equal(before, hero.EffectiveStats());
        Assert.Equal((9001, 1), Assert.Single(bag.Entries));
        Assert.True(EquipSwap.TryEquipFromBag(hero, bag, _catalog, 9001, out _));
        Assert.Equal((9000, 1), Assert.Single(bag.Entries));
        Assert.Equal(before.Atk + 20, hero.EffectiveStats().Atk);
    }

    [Fact]
    public void UpgradeFromEquipmentOnlyGrantsOnceAndEmptyBagStaysEmpty()
    {
        var folder = Directory.CreateTempSubdirectory("qhlc-bag-");
        try
        {
            var path = Path.Combine(folder.FullName, "legacy.json");
            var store = new CampaignStore(path);
            var old = CampaignSave.Capture(2, Hero(), new([9000])) with { Version = 1 };
            File.WriteAllText(path, JsonSerializer.Serialize(old, new JsonSerializerOptions { IgnoreReadOnlyProperties = true }));
            var (hero, bag) = store.Read(data => data.Restore(1, 2000, _catalog));
            Assert.Equal(1, bag.CountOf(9000));
            foreach (var item in Medicine.All)
            {
                Assert.Equal(item.InitialCount, bag.CountOf(item.Id));
                Assert.True(bag.TryRemove(item.Id, item.InitialCount));
            }
            Assert.True(EquipSwap.TryEquipFromBag(hero, bag, _catalog, 9000, out _));
            store.Write(CampaignSave.Capture(2, hero, bag));
            Assert.Empty(new CampaignStore(path).Read(s => s.Restore(1, 2000, _catalog)).Bag.Entries);
            Assert.Throws<InvalidDataException>(() => (old with { Bag = new() { [Powder.Id] = 1 } }).Restore(1, 2000, _catalog));
            Assert.Throws<InvalidDataException>(() => (old with { Version = 2, Bag = new() { [999999] = 1 } }).Restore(1, 2000, _catalog));
        }
        finally { folder.Delete(true); }
    }
}
