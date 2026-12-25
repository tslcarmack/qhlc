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

    /// <summary>独立核对每个出口的物理目标和一基落点，不能靠对图补齐返程。</summary>
    [Fact]
    public void CampaignUsesOnlyDirectedEventRoutes()
    {
        var assets = NtsPaths.ResolveAssetsRoot();
        var roads = new CampaignRoads(new EveArchive(assets));
        var actual = CampaignRegion.All.SelectMany(area =>
            roads.Bind(area.Id, NtsMap.LoadFromGround(assets, area.Id))
                .Select(g => (area.Id, g.Destination, g.Arrival.X, g.Arrival.Y))).Order().ToArray();
        (int, int, int, int)[] expected =
        [
            (10851, 10901, 930, 450), (10901, 10851, 730, 430), (10851, 12003, 530, 510),
            (12003, 12002, 130, 370), (12002, 12001, 110, 910), (12001, 12000, 1230, 590),
            (12000, 12421, 150, 810), (12421, 10965, 150, 3090), (10965, 12421, 850, 770),
            (12421, 12000, 2190, 190), (12000, 12001, 170, 1630), (12001, 12002, 1170, 510),
            (12002, 12003, 1210, 830)
        ];
        Assert.Equal(expected.Order(), actual);
        var home = NtsMap.LoadFromGround(assets, 10851);
        var exit = roads.Bind(10851, home).Single(g => g.Destination == 12003);
        Assert.Equal((2, 3, "涿郡"), ((int)exit.Trigger.Id, exit.DestinationKey, exit.Label));
        var north = roads.Bind(12421, NtsMap.LoadFromGround(assets, 12421)).Single(g => g.Destination == 10965);
        Assert.Equal("聖誕部落", north.Label);
        var fallback = new CampaignRoads(new EveArchive(assets), []).Bind(10851, home).Single(g => g.Destination == 12003);
        Assert.Equal(CampaignRegion.Get(12003).Name, fallback.Label);
        Assert.Equal(exit.Arrival, fallback.Arrival);
        Assert.Equal(Quest.Home, CampaignRegion.Get(12003).District);
        Assert.Equal(CampaignRegion.Get(Quest.Home).SpeakerName, CampaignRegion.Get(12003).SpeakerName);
    }

    [Fact]
    public void RegionsHaveWalkableEntrancesExitsEventsTilesAndNpcImages()
    {
        var assets = NtsPaths.ResolveAssetsRoot();
        var tiles = new MapTileArchive(assets);
        var npcs = NpcTable.Load(assets);
        var roads = new CampaignRoads(new EveArchive(assets));
        var maps = CampaignRegion.All.ToDictionary(a => a.Id, a => NtsMap.LoadFromGround(assets, a.Id));
        var exits = maps.ToDictionary(k => k.Key, k => roads.Bind(k.Key, k.Value));
        foreach (var (id, map) in maps)
        {
            var area = CampaignRegion.Get(id);
            var gates = exits[id];
            foreach (var gate in gates)
            {
                var rect = gate.Trigger;
                var left = (rect.Column - 1) * NtsMap.CellPixels;
                var top = (rect.Row - 1) * NtsMap.CellPixels;
                Assert.True(gate.Contains(new(left, top)));
                Assert.True(gate.Contains(gate.Sign));
                Assert.False(gate.Contains(new(left - 1, top)));
                Assert.False(gate.Contains(new(left + rect.Width * NtsMap.CellPixels, top)));
                Assert.False(gate.Contains(new(left, top + rect.Height * NtsMap.CellPixels)));
                Assert.DoesNotContain(area.Points, gate.Contains);
            }
            Assert.NotEmpty(map.Tiles);
            Assert.All(map.Tiles, t => Assert.True(tiles.TryReadJpeg(t.Scene, out var data) && data.Length > 0));
            var arrivals = exits.Values.SelectMany(list => list).Where(g => g.Destination == id).Select(g => g.Arrival);
            Assert.NotEmpty(arrivals);
            foreach (var entry in arrivals.Concat(area.Start == null ? [] : new[] { area.Start }))
            {
                Assert.True(map.CanWalk(entry.X, entry.Y));
                Assert.DoesNotContain(gates, g => g.Contains(entry));
                var (startX, startY) = NtsMap.PixelToCell(entry.X, entry.Y);
                foreach (var point in area.Points.Concat(gates.Select(g => g.Sign)))
                {
                    Assert.True(map.CanWalk(point.X, point.Y), point.ToString());
                    var (x, y) = NtsMap.PixelToCell(point.X, point.Y);
                    Assert.True(GridAStar.TryFindPath(map, startX, startY, x, y, out _), $"{id}: {entry} -> {point}");
                }
            }
            if (area.Residents.Count == 0) continue;
            var speaker = area.Residents.Single(r => r.Role == ResidentRole.Story);
            Assert.True(speaker.Point.InReach(speaker.Point));
            foreach (var resident in area.Residents)
            {
                var actor = new NpcCharacter(resident.Id, resident.Name, 0, default, new StubEquipCatalog(),
                    npcs.Single(n => n.Id == resident.Id).ModelId);
                var animator = new ActorAnimator();
                animator.NotifyFacing(4);
                animator.Tick(0, actor);
                Assert.True(animator.TryGetFrame(assets, actor, out _, out _, out _) && animator.LastFrameUsedNpcWholeImage);
            }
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
