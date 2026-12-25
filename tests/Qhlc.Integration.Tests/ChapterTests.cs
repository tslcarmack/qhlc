using System.Text.Json;
using Qhlc.Dialogue.Public;
using Qhlc.Inventory.Public;
using Qhlc.Player.Public;
using Qhlc.Quest.Public;
using Qhlc.Save.Public;
using Qhlc.World.Public;

namespace Qhlc.Integration.Tests;

/// <summary>从烽火复命到荀采入册，覆盖分支互斥、进度恢复与提交失败重试。</summary>
[Trait("TraceId", "TEST-0021")]
public sealed class ChapterTests
{
    private readonly StubEquipCatalog _catalog = new();
    private readonly PlayerCharacter _hero = new(1, "行舟", 2000, new HeroGrowth(HeroElement.Fire), new StubEquipCatalog());
    private static readonly ChapterDefinition Story = ChapterDefinition.Default;

    private CampaignSave AtSquare(ChapterStage stage, string route = "guard")
    {
        var point = CampaignRegion.Get(Story.Square).Residents.Single(r => r.Role == ResidentRole.Xun).Point;
        _hero.FootX = point.X;
        _hero.FootY = point.Y;
        return CampaignSave.Capture(Story.Square, _hero, new PlayerInventory(), new(QuestStage.Completed, route, true))
            with
        { Chapter = stage };
    }

    [Theory]
    [InlineData("guard", true)]
    [InlineData("signal", true)]
    [InlineData("guard", false)]
    [InlineData("signal", false)]
    public void RoutesRetainTheirOwnEvidenceAndConclusion(string route, bool lamp)
    {
        const QuestStage completed = QuestStage.Completed;
        var journal = AtSquare(ChapterStage.Waiting, route).RestoreChapter();
        void Choose(int map, ResidentRole role, ChapterAction action)
        {
            var next = journal.Preview(completed, map, role, action);
            Assert.NotNull(next);
            journal = new(next.Value, completed);
        }

        var offer = ChapterDialogue.Xun(journal, route, false, false);
        Assert.Equal(Story.Lines[route], offer.Pages[0]);
        Assert.Null(journal.Preview(QuestStage.Ready, Story.Square, ResidentRole.Xun, ChapterAction.Begin));
        Assert.Null(journal.Preview(completed, Story.Pass, ResidentRole.Xun, ChapterAction.Begin));
        Assert.Null(journal.Preview(completed, Story.Square, ResidentRole.Story, ChapterAction.Begin));
        Choose(Story.Square, ResidentRole.Xun, Assert.Single(offer.Choices).Action);
        Assert.Null(journal.Preview(completed, Story.Pass, ResidentRole.Child, ChapterAction.Defend));
        Choose(Story.Pass, ResidentRole.Story, Assert.Single(ChapterDialogue.Guan(journal)!.Choices).Action);
        Assert.Equal(2, ChapterDialogue.Child(journal).Choices.Length);
        Assert.Equal(ChapterStage.Well, journal.AfterBattle(Story.Pass, false, true));
        Assert.Equal(ChapterStage.Well, journal.AfterBattle(Story.Square, true, true));
        Assert.Equal(ChapterStage.Well, journal.AfterBattle(Story.Pass, true, false));
        if (lamp)
        {
            Choose(Story.Pass, ResidentRole.Child, ChapterAction.Defend);
            journal = new(journal.AfterBattle(Story.Pass, true, true), completed);
        }
        else
        {
            Choose(Story.Pass, ResidentRole.Child, ChapterAction.Borrow);
            Assert.Equal(ChapterStage.NeedRope, journal.AfterBattle(Story.Pass, true, true));
            Assert.Null(journal.Preview(completed, Story.Pass, ResidentRole.Child, ChapterAction.Rescue));
            Choose(Story.Pass, ResidentRole.Story, ChapterAction.Collect);
            Choose(Story.Pass, ResidentRole.Child, ChapterAction.Rescue);
        }
        var report = ChapterDialogue.Xun(journal, route, false, false);
        Assert.Equal(Story.Lines[lamp ? "lampEnd" : "ropeEnd"], report.Pages[0]);
        Choose(Story.Square, ResidentRole.Xun, Assert.Single(report.Choices).Action);
        Assert.Equal(lamp ? ChapterStage.LampDone : ChapterStage.RopeDone, journal.Stage);
        Assert.Empty(ChapterDialogue.Xun(journal, route, true, false).Choices);
        Assert.Null(journal.Preview(completed, Story.Square, ResidentRole.Xun, ChapterAction.Report));
    }

    [Fact]
    public void ReportAndInviteOnlyChangeLiveHeroAfterSuccessfulSave()
    {
        var save = AtSquare(ChapterStage.RopeReady);
        var growth = _hero.Growth!;
        void Submit(ChapterAction action, bool fail = false) =>
            ChapterSettlement.Commit(save, _hero, _catalog, Story.Officer, action,
                next => save = fail ? throw new IOException() : next);

        Assert.Throws<IOException>(() => Submit(ChapterAction.Report, true));
        Assert.Equal((1, 0, ChapterStage.RopeReady), (growth.Level, growth.Experience, save.Chapter!.Value));
        Submit(ChapterAction.Report);
        Assert.Equal(600, Story.Experience);
        Assert.Equal((6, 0, 0), (growth.Level, growth.Experience, growth.Coins));
        Assert.Equal(ChapterStage.RopeDone, save.Chapter);
        Assert.Throws<InvalidOperationException>(() => Submit(ChapterAction.Report));
        Assert.Throws<IOException>(() => Submit(ChapterAction.Invite, true));
        Assert.Empty(growth.Companions.Known);
        Submit(ChapterAction.Invite);
        Assert.Throws<InvalidOperationException>(() => Submit(ChapterAction.Invite));
        var restored = save.Restore(1, 2000, _catalog).Hero.Growth!;
        Assert.Equal(6, restored.Level);
        Assert.Equal(Story.Officer, Assert.Single(restored.Companions.Known));
        Assert.Empty(restored.Companions.Deployed);
    }

    [Fact]
    public void RemoteReportAndUnderLevelInvitationNeverWrite()
    {
        Assert.Throws<InvalidOperationException>(() => ChapterSettlement.Commit(AtSquare(ChapterStage.LampReady), _hero,
            _catalog, 12033, ChapterAction.Report, _ => Assert.Fail()));
        var remote = AtSquare(ChapterStage.LampReady) with { X = 0, Y = 0 };
        Assert.Throws<InvalidOperationException>(() => ChapterSettlement.Commit(remote, _hero, _catalog,
            Story.Officer, ChapterAction.Report, _ => Assert.Fail()));
        Assert.Throws<InvalidOperationException>(() => ChapterSettlement.Commit(AtSquare(ChapterStage.LampDone), _hero,
            _catalog, Story.Officer, ChapterAction.Invite, _ => Assert.Fail()));
    }

    [Fact]
    public void LegacySavesSkipOpeningButNewSavesRequireConsistentChapter()
    {
        var save = AtSquare(ChapterStage.Well, "signal");
        foreach (var invalid in new[] { save with { Chapter = null }, save with { Chapter = (ChapterStage)99 },
            save with { Beacon = QuestProgress.New }, save with { Chapter = ChapterStage.Opening } })
            Assert.Throws<InvalidDataException>(() => invalid.Restore(1, 2000, _catalog));

        var file = Path.GetTempFileName();
        try
        {
            var json = JsonSerializer.SerializeToNode(save)!.AsObject();
            json.Remove("Chapter");
            File.WriteAllText(file, json.ToJsonString());
            var store = new CampaignStore(file);
            Assert.Throws<InvalidDataException>(() => store.Read(data => data.RestoreChapter()));
            for (var version = 1; version <= 6; version++)
            {
                json["Version"] = version;
                File.WriteAllText(file, json.ToJsonString());
                var legacy = store.Read(data => data);
                var hero = legacy.Restore(1, 2000, _catalog).Hero;
                Assert.Equal((save.X, save.Y), (hero.FootX, hero.FootY));
                Assert.Equal(ChapterStage.Waiting, legacy.RestoreChapter().Stage);
                if (version >= 5) Assert.Equal(save.Beacon, legacy.RestoreJournal().Progress);
            }
        }
        finally { File.Delete(file); }
    }
}
