using Qhlc.Inventory.Public;
using Qhlc.Player.Public;
using Qhlc.Save.Public;

namespace Qhlc.Integration.Tests;

/// <summary>每个测试独占临时目录，验证真实文件替换和剧情存档恢复。</summary>
[Trait("TraceId", "TEST-0014")]
public sealed class CampaignStoreTests : IDisposable
{
    private readonly DirectoryInfo _dir = Directory.CreateTempSubdirectory("qhlc-tests-");
    private readonly StubEquipCatalog _catalog = new();
    private string Slot => Path.Combine(_dir.FullName, "story.json");
    public void Dispose() => _dir.Delete(true);

    private CampaignSave Start()
    {
        var hero = new PlayerCharacter(1, "离歌", 2000, new HeroGrowth(HeroElement.Water), _catalog)
        {
            FootX = 250,
            FootY = 190
        };
        var bag = new PlayerInventory([9000, 9000, 9100]);
        Assert.True(EquipSwap.TryEquipFromBag(hero, bag, _catalog, 9100, out _));
        hero.RewardVictory(1);
        Assert.True(hero.TryAllocate(new(1, 0, 1, 0, 0, 0)));
        hero.SetCurrentVitals(150, 31);
        return CampaignSave.Capture(2, hero, bag);
    }

    [Fact]
    public void ReloadRebuildsStatsAndNeverDuplicatesEquipment()
    {
        var store = new CampaignStore(Slot);
        store.Write(Start());
        var (hero, bag) = new CampaignStore(Slot).Read(data => data.Restore(1, 2000, _catalog));
        Assert.Equal(("离歌", 250, 190), (hero.Name, hero.FootX, hero.FootY));
        Assert.Equal((2, 20, 1), (hero.Growth!.Level, hero.Growth.Coins, hero.Growth.FreePoints));
        Assert.Equal((150, 31, 158), (hero.EffectiveStats().Hp, hero.EffectiveStats().Sp, hero.EffectiveStats().MaxHp));
        Assert.Equal(9100, Assert.Single(hero.Loadout.Equipped).Value);
        Assert.Equal((9000, 2), Assert.Single(bag.Entries));
        Assert.False(bag.TryRemove(9000, -1));
        Assert.False(bag.TryAdd(9000, int.MaxValue));
        Assert.False(File.Exists(Slot + ".tmp"));
    }

    [Fact]
    public void CorruptionFallsBackAndRepairPreservesKnownGoodBackup()
    {
        var store = new CampaignStore(Slot);
        var save = Start();
        store.Write(save);
        store.Write(save with { Coins = 40 });
        File.WriteAllText(Slot, "{");
        Assert.Equal(20, store.Read(data => data.Coins));
        Assert.True(store.Recovered);
        store.Write(save with { Coins = 60 });
        Assert.Equal(60, store.Read(data => data.Coins));
        File.Delete(Slot);
        Assert.Equal(20, store.Read(data => data.Coins));
    }

    [Fact]
    public void NewJourneyCannotRotateUnreadCorruptFileOverBackup()
    {
        var store = new CampaignStore(Slot);
        store.Write(Start());
        store.Write(Start() with { Coins = 40 });
        File.WriteAllText(Slot, "{");
        var restarted = new CampaignStore(Slot);
        restarted.Write(Start() with { Coins = 60 });
        File.Delete(Slot);
        Assert.Equal(20, restarted.Read(data => data.Coins));
        Assert.True(restarted.Recovered);
    }

    [Fact]
    public void UnknownVersionDoesNotSilentlyReplaceWithOlderBackup()
    {
        var store = new CampaignStore(Slot);
        store.Write(Start());
        store.Write(Start());
        File.WriteAllText(Slot, "{\"Version\":42}");
        Assert.Throws<NotSupportedException>(() => store.Read(data => data.Name));
        Assert.False(store.Recovered);
        Assert.Contains("42", File.ReadAllText(Slot));
    }

    [Fact]
    public void RejectsMissingFieldsDuplicateSlotsAndOverspending()
    {
        var store = new CampaignStore(Slot);
        var save = Start();
        File.WriteAllText(Slot, "{\"Version\":1}");
        Assert.Throws<InvalidDataException>(() => store.Read(data => data.Name));
        foreach (var invalid in new[] { save with { Equipment = [9000, 9001] }, save with { Hp = 999 },
            save with { Bag = new() { [9000] = -1 } }, save with { Spent = new(4, 0, 0, 0, 0, 0) } })
            Assert.Throws<InvalidDataException>(() => invalid.Restore(1, 2000, _catalog));
    }
}
