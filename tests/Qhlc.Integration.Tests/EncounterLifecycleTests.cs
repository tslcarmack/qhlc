using Qhlc.Combat.Public;
using Qhlc.Core.Nts;
using Qhlc.Core.Public;
using Qhlc.Inventory.Public;
using Qhlc.Player.Public;
using Qhlc.World.Public;

namespace Qhlc.Integration.Tests;

public class EncounterLifecycleTests
{
    private static readonly ResolvedContent Area = new(1, "Town", [1, 2], [3], new Dictionary<int, int>(), new Dictionary<int, int>());

    private static CharacterRoster Roster(ResolvedContent content) => new(content, new StubEquipCatalog(),
    [
        new NpcRecord(1, "Hero", 1, 1, 100, 30, 15, 5, 3, 10, 0),
        new NpcRecord(2, "Ally", 2, 1, 70, 20, 10, 4, 6, 8, 0),
        new NpcRecord(3, "Enemy", 3, 1, 90, 10, 5, 2, 1, 2, 0),
    ]);

    private static NtsMap Map(int _) => new(600, 600, 30, 30, new byte[900], []);

    [Fact]
    public void Returning_to_the_same_area_reuses_map_party_and_encounter_gate()
    {
        var factory = new WorldSessionFactory(Map, Roster);
        var world = factory.Open(Area);
        var enemy = Assert.Single(world.MapNpcs);
        Assert.Equal("Hero", world.Player.Name);
        Assert.Equal(90, enemy.EffectiveStats().Hp);
        Assert.False(world.TryEncounter());
        world.PlayerX = enemy.FootX;
        world.PlayerY = enemy.FootY;
        Assert.True(world.TryEncounter());
        world.MarkEncounterConsumed();
        var resume = new WorldSessionFactory(_ => throw new InvalidOperationException(), _ => throw new InvalidOperationException());
        var restored = resume.Open(Area, world);
        Assert.Same(world, restored);
        Assert.False(restored.TryEncounter());
        restored.PlayerX += 100;
        Assert.False(restored.TryEncounter());
        restored.PlayerX = enemy.FootX;
        Assert.True(restored.TryEncounter());
        Assert.NotSame(world, factory.Open(Area with { AreaId = 2 }, world));
    }

    [Fact]
    public void Finished_encounter_writes_party_once_without_modifying_map_opponents()
    {
        var world = new WorldSessionFactory(Map, Roster).Open(Area);
        var encounter = new BattleEncounter(world.Party, world.MapNpcs, [], [[]], [[]]);
        var battle = encounter.Battle;
        Assert.Throws<InvalidOperationException>(() => encounter.Complete());
        var hero = battle.Units.Single(u => u.Leader);
        var enemy = Assert.Single(battle.TargetCandidates(hero, null));
        hero.Hp = 0;
        hero.Sp = 4;
        enemy.Hp = 20;
        battle.BeginInteractiveRound();
        battle.ExecuteAction(new BattleAction(battle.CurrentActor!.Uid, BattleActionKind.Defend), new Random(1));
        battle.RunAuto(new Random(2));
        Assert.Equal(100, world.Player.EffectiveStats().Hp);
        var outcome = encounter.Complete();
        Assert.Equal(1, outcome.WinnerTeam);
        Assert.Equal(1, world.Player.EffectiveStats().Hp);
        Assert.Equal(4, world.Player.EffectiveStats().Sp);
        Assert.Equal(90, world.MapNpcs[0].EffectiveStats().Hp);
        world.Player.SetCurrentVitals(80, 10);
        Assert.Same(outcome, encounter.Complete());
        Assert.Equal(80, world.Player.EffectiveStats().Hp);
    }

    [Fact]
    public void Loadouts_rotate_by_slot_and_unlocking_skills_only_changes_the_party()
    {
        var world = new WorldSessionFactory(Map, Roster).Open(Area);
        SkillRecord[] rows = [new(10001, "Stone", 1, 2, 1, 1), new(10002, "Wood", 1, 3, 1, 1)];
        BattleEncounter Start(bool unlock) => new(world.Party, world.MapNpcs, rows,
            [[10001, 99999]], [[10002]], unlock);
        var normal = Start(false);
        Assert.Equal(2, normal.AllyCount);
        Assert.All(normal.Battle.Units.Where(u => u.Team == 0), u => Assert.Equal(new[] { 10001 }, u.Skills));
        var unlocked = Start(true);
        Assert.All(unlocked.Battle.Units.Where(u => u.Team == 0), u => Assert.Equal(new[] { 10001, 10002 }, u.Skills));
        Assert.Equal(new[] { 10002 }, unlocked.Battle.Units.Single(u => u.Team == 1).Skills);
    }
}
