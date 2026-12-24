using System.Text.Json;
using Qhlc.Inventory.Public;
using Qhlc.Player.Public;
using Qhlc.Quest.Public;
using Qhlc.Save.Public;
using Qhlc.World.Public;

namespace Qhlc.Integration.Tests;

/// <summary>四方委托跨地图、与烽火任务并存、旧档和非法履历校验。</summary>
[Trait("TraceId", "TEST-0020")]
public sealed class FactionTests
{
    private static readonly FactionRules Rules = FactionRules.Default;
    private readonly StubEquipCatalog _items = new();
    private readonly PlayerInventory _bag = new();
    private readonly PlayerCharacter _hero = new(1, "云岫", 2000, new HeroGrowth(HeroElement.Water), new StubEquipCatalog());
    private TownAccount At(int area) => new(_hero, _bag, area, () => { });

    [Theory]
    [InlineData(Faction.Wei)]
    [InlineData(Faction.Shu)]
    [InlineData(Faction.Wu)]
    [InlineData(Faction.Qun)]
    public void ReportAndOathOnlyOnce(Faction id)
    {
        Assert.Equal(Rules.Town, CampaignRegion.Get(12003).District);
        Assert.Equal(Rules.Camp, CampaignRegion.Get(Rules.Camp).District);
        var home = At(Rules.Town);
        var job = Rules.Get(id);
        var office = home.Growth.Factions;
        var other = job.Area == Rules.Town ? Rules.Camp : Rules.Town;
        Assert.False(office.HasPass);
        Assert.Throws<InvalidOperationException>(() => At(Rules.Camp).Execute(id, FactionAction.Accept));
        Assert.Throws<InvalidOperationException>(() => home.Execute(id, FactionAction.Pledge));
        home.Execute(id, FactionAction.Accept);
        home.Execute(id, FactionAction.Withdraw);
        Assert.Null(office.Current);
        home.Execute(id, FactionAction.Accept);
        Assert.Throws<InvalidOperationException>(() => home.Execute(id, FactionAction.Report));
        office.RecordBattle(other, true, false);
        office.RecordBattle(job.Area, true, true);
        office.RecordBattle(job.Area, false, false);
        Assert.False(office.Progress.Ready);
        office.RecordBattle(job.Area, true, false);
        if (!job.Patrol)
        {
            Assert.False(office.Progress.Ready);
            Assert.Throws<InvalidOperationException>(() => At(job.Area).Execute(id, FactionAction.Supply));
            Assert.True(_bag.TryAdd(job.Item, job.Count));
            Assert.Throws<InvalidOperationException>(() => At(other).Execute(id, FactionAction.Supply));
            At(job.Area).Execute(id, FactionAction.Supply);
            Assert.Equal(0, _bag.CountOf(job.Item));
            Assert.Throws<InvalidOperationException>(() => At(job.Area).Execute(id, FactionAction.Supply));
        }
        Assert.True(office.Progress.Ready);
        Assert.Throws<InvalidOperationException>(() => home.Execute(id, FactionAction.Withdraw));
        Assert.Throws<InvalidOperationException>(() => At(Rules.Camp).Execute(id, FactionAction.Report));
        home.Execute(id, FactionAction.Report);
        Assert.Throws<InvalidOperationException>(() => home.Execute(id, FactionAction.Report));
        Assert.Throws<InvalidOperationException>(() => home.Execute(id, FactionAction.Accept));
        Assert.Equal(job.Pay, home.Growth.Coins);
        Assert.Equal(job.Rank, office.Reputation(id));
        Assert.False(office.HasPass);
        home.Execute(id, FactionAction.Pledge);
        Assert.True(office.HasPass);
        foreach (var h in Rules.Houses)
        {
            Assert.Throws<InvalidOperationException>(() => home.Execute(h.Id, FactionAction.Pledge));
            Assert.Throws<InvalidOperationException>(() => home.Execute(h.Id, FactionAction.Accept));
        }
        var beacon = new QuestProgress(QuestStage.Completed, "guard", true);
        var save = CampaignSave.Capture(Rules.Camp, _hero, _bag, beacon);
        var growth = save.Restore(1, 2000, _items).Hero.Growth!;
        Assert.Equal(beacon, save.RestoreJournal().Progress);
        Assert.Equal(HeroElement.Water, growth.Element);
        Assert.Equal(id, growth.Factions.Patron!.Id);
        Assert.Equal(job.Rank + Rules.OathRank, growth.Factions.Reputation(id));
        Assert.Equal(job.Pay, growth.Coins);
    }

    [Fact]
    public void FailedSavesUndoSupplyAndPay()
    {
        var id = Faction.Shu;
        var home = At(Rules.Town);
        var broken = new TownAccount(_hero, _bag, Rules.Town, () => throw new IOException());
        var job = Rules.Get(id);
        _bag.TryAdd(job.Item, job.Count);
        home.Execute(id, FactionAction.Accept);
        Assert.Throws<IOException>(() => broken.Execute(id, FactionAction.Supply));
        Assert.Equal(job.Count, _bag.CountOf(job.Item));
        home.Execute(id, FactionAction.Supply);
        Assert.Throws<IOException>(() => broken.Execute(id, FactionAction.Report));
        Assert.True(home.Growth.Factions.Progress.Ready);
        Assert.Equal(0, home.Growth.Coins);
        Assert.Empty(home.Growth.Factions.Progress.Completed);
    }

    [Fact]
    public void InvalidProgressIsRejected()
    {
        var save = CampaignSave.Capture(Rules.Town, _hero, _bag);
        foreach (var invalid in new FactionProgress?[] { null, new(0, 0, true, []), new(Faction.Wei, 0, false, []),
            new(0, (Faction)99, false, []), new(0, 0, false, [Faction.Wu, Faction.Wu]),
            new(0, Faction.Wei, false, [Faction.Wei]), new(Faction.Qun, Faction.Wu, false, [Faction.Qun]) })
            Assert.Throws<InvalidDataException>(() => (save with { Factions = invalid }).Restore(1, 2000, _items));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void OnlyLegacyFilesMayOmitFactions(int version)
    {
        var dir = Directory.CreateTempSubdirectory("qhlc-factions-");
        try
        {
            var slot = Path.Combine(dir.FullName, "hero.json");
            var beacon = new QuestProgress(QuestStage.Completed, "signal", true);
            var save = CampaignSave.Capture(Rules.Town, _hero, _bag, beacon) with { Version = version };
            var json = JsonSerializer.SerializeToNode(save)!.AsObject();
            json.Remove("Factions");
            if (version < 5) json.Remove("Beacon");
            File.WriteAllText(slot, json.ToJsonString());
            var store = new CampaignStore(slot);
            if (version == 6)
            {
                Assert.Throws<InvalidDataException>(() => store.Read(s => s));
                return;
            }
            var old = store.Read(s => s);
            Assert.Null(old.Restore(1, 2000, _items).Hero.Growth!.Factions.Patron);
            Assert.Equal(version == 5 ? beacon : QuestProgress.New, old.RestoreJournal().Progress);
            Assert.Equal(json.ToJsonString(), File.ReadAllText(slot));
        }
        finally { dir.Delete(true); }
    }
}
