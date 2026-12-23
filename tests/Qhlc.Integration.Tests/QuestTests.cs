using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;
using Qhlc.Dialogue.Public;
using Qhlc.Inventory.Public;
using Qhlc.Player.Public;
using Qhlc.Quest.Public;
using Qhlc.World.Public;

namespace Qhlc.Integration.Tests;

/// <summary>烽火委托的真实地图资源、条件分支和重入验证。</summary>
[Trait("TraceId", "TEST-0019")]
public sealed class QuestTests
{
    private static readonly QuestDefinition Quest = QuestDefinition.Beacon;

    [Fact]
    public void RegionsHaveRoundTripTilesWalkableEventsAndNpcImages()
    {
        var assets = NtsPaths.ResolveAssetsRoot();
        var tiles = new MapTileArchive(assets);
        var npcs = NpcTable.Load(assets);
        foreach (var id in new[] { Quest.Home, Quest.Field })
        {
            var area = CampaignRegion.Get(id);
            Assert.Equal(id, area.Travel(area.Exit).Travel(id).Id);
            Assert.Throws<InvalidOperationException>(() => area.Travel(id));
            var map = NtsMap.LoadFromGround(assets, id);
            Assert.NotEmpty(map.Tiles);
            Assert.All(map.Tiles, t => Assert.True(tiles.TryReadJpeg(t.Scene, out var data) && data.Length > 0));
            Assert.True(map.CanWalk(area.X, area.Y));
            if (area.Chest is { } chest) Assert.True(map.CanWalk(chest.X, chest.Y));
            var actor = new NpcCharacter(area.Speaker, area.SpeakerName, 0, default, new StubEquipCatalog(),
                npcs.Single(n => n.Id == area.Speaker).ModelId);
            var animator = new ActorAnimator();
            animator.NotifyFacing(4);
            animator.Tick(0, actor);
            Assert.True(animator.TryGetFrame(assets, actor, out _, out _, out _) && animator.LastFrameUsedNpcWholeImage);
        }
        Assert.Throws<InvalidDataException>(() => CampaignRegion.Get(-1));
    }

    [Theory]
    [InlineData("guard", true)]
    [InlineData("signal", false)]
    public void DialogueIsReadOnlyAndRoutesCannotCross(string route, bool combat)
    {
        var fresh = new QuestJournal(Quest, QuestProgress.New);
        var offer = QuestDialogue.Read(fresh, Quest.Home);
        Assert.Equal(2, offer.Choices.Count);
        var accept = offer.Choices.Single(c => c.Command.RouteId == route).Command;
        Assert.Empty(QuestDialogue.Read(fresh, Quest.Field).Choices);
        Assert.Null(fresh.Preview(Quest.Field, accept));
        Assert.Null(fresh.Preview(Quest.Home, accept with { RouteId = "unknown" }));
        var next = fresh.Preview(Quest.Home, accept)!;
        Assert.Equal(QuestProgress.New, fresh.Progress);
        var active = new QuestJournal(Quest, next.Next);
        Assert.Null(active.Preview(Quest.Home, accept));
        Assert.Null(active.Preview(Quest.Home, new(QuestAction.Report)));
        Assert.Null(active.Preview(Quest.Home, new(QuestAction.Deliver)));
        Assert.Same(active, active.AfterBattle(Quest.Home, true, false));
        Assert.Same(active, active.AfterBattle(Quest.Field, true, true));
        Assert.Same(active, active.AfterBattle(Quest.Field, false, false));
        var victory = active.AfterBattle(Quest.Field, true, false);
        var letter = active.Preview(Quest.Field, new(QuestAction.Deliver));
        Assert.Equal(combat, letter == null);
        Assert.Equal(combat, victory.Progress.Stage == QuestStage.Ready);
        Assert.Equal(combat, QuestDialogue.Read(active, Quest.Field).Choices.Count == 0);
        var ready = combat ? victory : new QuestJournal(Quest, letter!.Next);
        var report = Assert.Single(QuestDialogue.Read(ready, Quest.Home).Choices).Command;
        Assert.Null(ready.Preview(Quest.Field, report));
        var completed = new QuestJournal(Quest, ready.Preview(Quest.Home, report)!.Next);
        Assert.Null(completed.Preview(Quest.Home, report));
        Assert.Equal(active.Route!.Ending, QuestDialogue.Read(completed, Quest.Home).Line);
    }
}
