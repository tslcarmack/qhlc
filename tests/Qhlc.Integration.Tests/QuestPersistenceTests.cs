using System.Text.Json;
using Qhlc.Inventory.Public;
using Qhlc.Player.Public;
using Qhlc.Quest.Public;
using Qhlc.Save.Public;

namespace Qhlc.Integration.Tests;

/// <summary>用独立文件验证任务迁移、非法状态、提交失败和重复领取。</summary>
[Trait("TraceId", "TEST-0019")]
public sealed class QuestPersistenceTests : IDisposable
{
    private readonly DirectoryInfo _dir = Directory.CreateTempSubdirectory("qhlc-quest-");
    private static readonly QuestDefinition Quest = QuestDefinition.Beacon;
    private readonly PlayerInventory _bag = new();
    private readonly PlayerCharacter _hero = new(1, "离歌", 2000, new HeroGrowth(HeroElement.Fire), new StubEquipCatalog());
    private string Slot => Path.Combine(_dir.FullName, "save.json");

    public void Dispose() => _dir.Delete(true);

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void LegacyMissingQuestIsNotRewritten(int version)
    {
        var save = CampaignSave.Capture(Quest.Home, _hero, _bag) with { Version = version };
        var node = JsonSerializer.SerializeToNode(save)!.AsObject();
        node.Remove("Beacon");
        if (version < 4)
        {
            node.Remove("Companions");
            node.Remove("Deployed");
        }
        if (version < 3)
        {
            node.Remove("SkillRanks");
            node.Remove("Loadout");
        }
        File.WriteAllText(Slot, node.ToJsonString());
        var old = new CampaignStore(Slot).Read(s => s);
        Assert.Equal(QuestProgress.New, old.RestoreJournal().Progress);
        Assert.Equal("离歌", old.Restore(1, 2000, new StubEquipCatalog()).Hero.Name);
        Assert.Equal(node.ToJsonString(), File.ReadAllText(Slot));
    }

    [Fact]
    public void InvalidProgressCannotResetRewards()
    {
        var save = CampaignSave.Capture(Quest.Field, _hero, _bag);
        foreach (var bad in new QuestProgress?[] { null, new(QuestStage.Active, "", true),
            new(QuestStage.Available, "guard", false), new(QuestStage.Ready, "unknown", false),
            new((QuestStage)999, "signal", true) })
            Assert.Throws<InvalidDataException>(() => (save with { Beacon = bad }).Restore(1, 2000, new StubEquipCatalog()));
        foreach (var field in new[] { "Stage", "RouteId", "ChestOpened" })
        {
            var node = JsonSerializer.SerializeToNode(save)!.AsObject();
            node["Beacon"]!.AsObject().Remove(field);
            File.WriteAllText(Slot, node.ToJsonString());
            Assert.Throws<InvalidDataException>(() => new CampaignStore(Slot).Read(s => s.RestoreJournal()));
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FailedWriteRollsBackAndSuccessfulReloadRefusesDuplicate(bool chest)
    {
        var journal = new QuestJournal(Quest, new(QuestStage.Ready, "guard", false));
        var cmd = new QuestCommand(chest ? QuestAction.OpenChest : QuestAction.Report);
        var area = chest ? Quest.Field : Quest.Home;
        var item = journal.Preview(area, cmd)!.Reward!;
        Assert.True(_bag.TryAdd(item.Item, 2));
        var store = new CampaignStore(Slot);
        void Write(QuestProgress progress) => store.Write(CampaignSave.Capture(area, _hero, _bag, progress));
        Write(journal.Progress);
        Assert.Throws<IOException>(() => journal.Commit(area, cmd, _bag, _ => throw new IOException()));
        Assert.Equal(2, _bag.CountOf(item.Item));
        Assert.Equal(journal.Progress, store.Read(s => s.RestoreJournal()).Progress);
        var done = journal.Commit(area, cmd, _bag, Write);
        var saved = new CampaignStore(Slot).Read(s => s);
        var restored = saved.RestoreJournal();
        Assert.Equal(done.Progress, restored.Progress);
        Assert.Throws<InvalidOperationException>(() => restored.Commit(area, cmd, _bag, Write));
        Assert.Equal(item.Count + 2, _bag.CountOf(item.Item));
        Assert.Equal(_bag.CountOf(item.Item), saved.Bag[item.Item]);
    }

    [Fact]
    public void FullStackKeepsChestAvailable()
    {
        var journal = new QuestJournal(Quest, QuestProgress.New);
        var cmd = new QuestCommand(QuestAction.OpenChest);
        Assert.Null(journal.Preview(Quest.Home, cmd));
        Assert.True(_bag.TryAdd(Quest.ChestReward.Item, int.MaxValue));
        Assert.Throws<InvalidOperationException>(() => journal.Commit(Quest.Field, cmd, _bag, _ => Assert.Fail()));
        Assert.NotNull(journal.Preview(Quest.Field, cmd));
        Assert.Equal(int.MaxValue, _bag.CountOf(Quest.ChestReward.Item));
    }
}
