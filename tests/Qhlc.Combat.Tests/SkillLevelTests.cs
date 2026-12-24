using Qhlc.Combat.Public;
using Qhlc.Core.Nts.Tables;

namespace Qhlc.Combat.Tests;

/// <summary>使用实际技能行验证每次施法独立、等级分段、状态清理和预览一致性。</summary>
[Trait("TraceId", "TEST-0020")]
public sealed class SkillLevelTests
{
    private sealed class FixedRoll(double value) : Random
    {
        internal int Count { get; private set; }
        public override double NextDouble() { Count++; return value; }
    }

    private static Battle CastScene(int id, int level, int enemies = 1, int? counter = null)
    {
        var ranks = new Dictionary<int, int> { [id] = level };
        var hero = BattleUnit.Create(1, "主角", hp: 5000, agi: 100, maxSp: 2000, skills: [id], skillRanks: ranks);
        var foes = Enumerable.Range(0, enemies).Select(i => BattleUnit.Create(10 + i, "对手", 1, i,
            hp: 5000, maxSp: 500, skills: counter is int skill ? [skill] : [])).ToArray();
        var battle = new Battle([hero], foes, NtsTemplates.Default.Skills);
        ranks.Clear();
        battle.BeginInteractiveRound();
        return battle;
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(5, 5)]
    [InlineData(20, 5)]
    public void MirrorOnlyConsumesOneChargePerInterceptedCommand(int level, int charges)
    {
        var battle = CastScene(10015, level, charges + 1, 13010);
        var hero = battle.Units[0];
        var rng = new FixedRoll(0.9);
        battle.ExecuteAction(new(1, BattleActionKind.Skill, 10015, [1]), rng);
        for (var i = 0; i < charges; i++)
        {
            Assert.Equal(charges - i, hero.RemainingCharges(BattleStatus.Mirror));
            var hit = Assert.Single(battle.ExecuteAction(new(10 + i, BattleActionKind.Skill, 13010, [1]), rng).Hits);
            Assert.Equal(HitKind.Reflect, hit.Kind);
            Assert.Equal(10 + i, hit.Target);
        }
        Assert.Null(hero.RemainingCharges(BattleStatus.Mirror));
        Assert.False(hero.Statuses.ContainsKey(BattleStatus.Mirror));
        Assert.Equal(5000, hero.Hp);
        Assert.Equal(HitKind.Damage, Assert.Single(battle.ExecuteAction(new(10 + charges, Targets: [1]), rng).Hits).Kind);
    }

    [Fact]
    public void MirrorRecastDispelAndTimeoutClearBothCounters()
    {
        var battle = CastScene(10015, 5, counter: 10014);
        var hero = battle.Units[0];
        var rng = new Random(1);
        var mirror = new BattleAction(1, BattleActionKind.Skill, 10015, [1]);
        battle.ExecuteAction(mirror, rng);
        battle.ExecuteAction(new(10, Targets: [1]), rng);
        Assert.Equal(4, hero.RemainingCharges(BattleStatus.Mirror));
        battle.BeginInteractiveRound();
        battle.ExecuteAction(mirror, rng);
        Assert.Equal(5, hero.RemainingCharges(BattleStatus.Mirror));
        battle.ExecuteAction(new(10, BattleActionKind.Skill, 10014, [1]), rng);
        Assert.Null(hero.RemainingCharges(BattleStatus.Mirror));
        for (var i = 0; i < 5; i++)
        {
            battle.BeginInteractiveRound();
            battle.ExecuteAction(i == 0 ? mirror : new(1, BattleActionKind.Defend), rng);
            Assert.Equal(5 - i, hero.Statuses[BattleStatus.Mirror]);
            Assert.Equal(5, hero.RemainingCharges(BattleStatus.Mirror));
            battle.ExecuteAction(new(10, BattleActionKind.Defend), rng);
        }
        Assert.Null(hero.RemainingCharges(BattleStatus.Mirror));
        Assert.Empty(hero.Statuses);
    }

    [Theory]
    [InlineData(1, 0.49, 2)]
    [InlineData(1, 0.50, 0)]
    [InlineData(10, 0.50, 6)]
    [InlineData(10, 0.95, 0)]
    public void FreezeRollsOnlyAtImpactAndAppliesDefenseLoss(int level, double roll, int turns)
    {
        var battle = CastScene(11014, level);
        var action = new BattleAction(1, BattleActionKind.Skill, 11014, [10]);
        var hero = battle.Units[0];
        var foe = battle.Units[1];
        var rng = new FixedRoll(roll);
        var before = ReferenceFormula.Physical(hero, foe, 100, () => 0.9);
        Assert.Same(foe, Assert.Single(battle.PreviewSkillTargets(action)));
        Assert.Same(foe, Assert.Single(battle.PreviewSkillTargets(action)));
        Assert.Equal(2000, hero.Sp);
        Assert.Empty(foe.Statuses);
        var hit = Assert.Single(battle.ExecuteAction(action, rng).Hits);
        Assert.Equal(1, rng.Count);
        Assert.Equal(turns, foe.FrozenTurns);
        Assert.Equal(turns == 0 ? HitKind.Block : HitKind.Applied, hit.Kind);
        Assert.Equal(1960, hero.Sp);
        var after = ReferenceFormula.Physical(hero, foe, 100, () => 0.9);
        if (turns == 6) Assert.True(after.Damage > before.Damage);
        if (turns == 0) Assert.Equal(before, after);
    }

    [Theory]
    [InlineData(1, 3, 0)]
    [InlineData(3, 3, 0)]
    [InlineData(4, 4, 1)]
    [InlineData(6, 4, 1)]
    [InlineData(7, 6, 2)]
    [InlineData(9, 6, 2)]
    [InlineData(10, 10, 3)]
    public void SummonsResolveActualCellsAndKeepOriginalCost(int level, int count, int stage)
    {
        foreach (var id in new[] { 10016, 11016, 12016, 13015 })
        {
            var battle = CastScene(id, level, 10);
            var skill = battle.Skills[id];
            var hero = battle.Units[0];
            Assert.Equal(id + stage, skill.For(hero).PresentationId);
            Assert.Equal(id, skill.For(battle.Units[1]).PresentationId);
            Assert.Equal(id, skill.PresentationId);
            var action = new BattleAction(1, BattleActionKind.Skill, id, [17]);
            var targets = battle.PreviewSkillTargets(action);
            Assert.Equal(count, targets.Count);
            Assert.Equal(7, targets[0].Slot);
            if (count < 10)
            {
                int[] slots = count switch { 3 => [6, 7, 8], 4 => [2, 6, 7, 8], _ => [1, 2, 3, 6, 7, 8] };
                Assert.Equal(slots, targets.Select(u => u.Slot).Order());
            }
            var hits = battle.ExecuteAction(action, new FixedRoll(0.1)).Hits;
            Assert.Equal(targets.Select(u => u.Uid), hits.Where(h => h.Kind == HitKind.Damage).Select(h => h.Target));
            Assert.Equal(2000 - skill.Row.Mp, hero.Sp);
            if (id is 10016 or 13015)
                Assert.All(targets, u => Assert.Equal(new[] { 3, 4, 4, 5 }[stage],
                    u.Statuses[id == 10016 ? BattleStatus.Stun : BattleStatus.Whirlwind]));
        }
    }

    [Fact]
    public void CornersAndHolesDoNotPullInDistantUnits()
    {
        var battle = CastScene(12016, 7, 10);
        battle.Units[2].Hp = 0;
        var targets = battle.PreviewSkillTargets(new(1, BattleActionKind.Skill, 12016, [10, 14]));
        Assert.Equal(new[] { 0, 5, 6 }, targets.Select(u => u.Slot));
    }

    [Theory]
    [InlineData(11009)]
    [InlineData(11010)]
    public void GroupRecoveryScalesAndExcludesInvalidTargets(int id)
    {
        foreach (var level in new[] { 1, 5, 10 })
        {
            var team = Enumerable.Range(0, 10).Select(i => BattleUnit.Create(i + 1, "队员", slot: i,
                hp: 500, maxSp: 500, sp: 100, skills: [id], skillRanks: new Dictionary<int, int> { [id] = level })).ToArray();
            foreach (var member in team) member.Hp = 100;
            var battle = new Battle(team, [BattleUnit.Create(20, "对手", 1)], NtsTemplates.Default.Skills);
            battle.BeginInteractiveRound();
            var action = new BattleAction(1, BattleActionKind.Skill, id, [3]);
            var targets = battle.PreviewSkillTargets(action);
            Assert.Equal(Math.Min(level, id == 11009 ? 9 : 10), targets.Count);
            Assert.Equal(3, targets[0].Uid);
            Assert.Equal(targets.Select(u => u.Uid), battle.ExecuteAction(action, new Random(1)).Hits.Select(h => h.Target));
        }
    }

    [Fact]
    public void ReviveAndAttackUseTheCasterRank()
    {
        var damages = new List<int>();
        foreach (var level in new[] { 1, 10 })
        {
            var battle = CastScene(12002, level);
            damages.Add(Assert.Single(battle.ExecuteAction(battle.PlanFor(battle.Units[0]), new FixedRoll(0.5)).Hits).Amount);
        }
        Assert.True(damages[1] > damages[0]);
        var healer = BattleUnit.Create(1, "治疗", maxSp: 500, skills: [11013], skillRanks: new Dictionary<int, int> { [11013] = 10 });
        var fallen = BattleUnit.Create(2, "队友", slot: 1);
        fallen.Hp = 0;
        var scene = new Battle([healer, fallen], [BattleUnit.Create(3, "对手", 1)], NtsTemplates.Default.Skills);
        scene.BeginInteractiveRound();
        scene.ExecuteAction(scene.PlanFor(scene.Units[0]), new Random(1));
        Assert.Equal(fallen.MaxHp, scene.Units[1].Hp);
    }
}
