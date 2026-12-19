using Qhlc.Combat.Public;

namespace Qhlc.Combat.Tests;

public class BattleTests
{
    [Theory]
    [InlineData(0, -1, new int[] { 0, 5 })]
    [InlineData(2, -1, new int[] { 2, 7 })]
    [InlineData(9, -1, new int[] { 9, 4 })]
    [InlineData(4, 9, new int[] { 4 })]
    [InlineData(6, 1, new int[] { 6 })]
    public void Roll_stone_hits_only_the_selected_column(int slot, int gap, int[] expected)
    {
        var caster = BattleUnit.Create(1, "caster", agi: 90, skills: [10007]);
        var enemies = Enumerable.Range(0, BattleFormation.Capacity).Where(i => i != gap)
            .Select(i => BattleUnit.Create(100 + i, "target", team: 1, slot: i, hp: 500)).ToArray();
        var battle = new Battle([caster], enemies, [new(10007, "滾石", 1, 17, 5, 2)]);
        battle.BeginInteractiveRound();
        var cast = new BattleAction(1, BattleActionKind.Skill, 10007, [100 + slot]);
        Assert.Equal(expected, battle.PreviewSkillTargets(cast).Select(u => u.Slot));
        var step = battle.ExecuteAction(cast, new Random(0));
        Assert.Equal(expected, step.Hits.Select(h => h.Target - 100));
    }

    [Theory]
    [Trait("TraceId", "TEST-0013")]
    [InlineData(2, 6, new int[] { 2, 0, 1, 3, 4 })]
    [InlineData(7, 8, new int[] { 7, 5, 6, 9 })]
    public void Horizontal_crush_hits_only_the_selected_rank(int slot, int gap, int[] expected)
    {
        var caster = BattleUnit.Create(1, "caster", agi: 90, skills: [10024]);
        var enemies = Enumerable.Range(0, BattleFormation.Capacity).Where(i => i != gap)
            .Select(i => BattleUnit.Create(100 + i, "target", team: 1, slot: i, hp: 500)).ToArray();
        var battle = new Battle([caster], enemies, [new(10024, "橫掃千軍", 1, 17, 5, 5)]);
        battle.BeginInteractiveRound();
        var cast = new BattleAction(1, BattleActionKind.Skill, 10024, [100 + slot]);
        Assert.Equal(expected, battle.PreviewSkillTargets(cast).Select(u => u.Slot));
        var step = battle.ExecuteAction(cast, new Random(0));
        Assert.Equal(expected, step.Hits.Select(h => h.Target - 100));
    }

    [Theory]
    [InlineData(2, -1, new int[] { 2, 1, 3 })]
    [InlineData(4, -1, new int[] { 4, 3 })]
    [InlineData(5, -1, new int[] { 5, 6 })]
    [InlineData(7, 6, new int[] { 7, 8 })]
    [InlineData(9, 8, new int[] { 9 })]
    public void Throw_stone_resolves_only_occupied_neighbours_in_the_same_row(int center, int gap, int[] expected)
    {
        var caster = BattleUnit.Create(1, "caster", agi: 90, skills: [10005]);
        var enemies = Enumerable.Range(0, 10).Where(i => i != gap)
            .Select(i => BattleUnit.Create(100 + i, "target", team: 1, slot: i, hp: 500)).ToArray();
        var battle = new Battle([caster], enemies, [new(10005, "投石", 1, 17, 5, 3)]);
        battle.BeginInteractiveRound();
        var cast = new BattleAction(1, BattleActionKind.Skill, 10005, [100 + center]);
        Assert.Equal(expected, battle.PreviewSkillTargets(cast).Select(u => u.Slot));
        var step = battle.ExecuteAction(cast, new Random(0));
        Assert.Equal(expected, step.Hits.Select(h => h.Target - 100));
    }

    [Fact]
    public void Formation_holds_two_rows_per_team_and_rejects_overflow()
    {
        var allies = Team(0);
        var enemies = Team(1);
        var battle = new Battle(allies, enemies, [new(12003, "火箭", 3, 15, 2, 8)]);

        Assert.Equal((0, 0), BattleFormation.Cell(0));
        Assert.Equal((0, 4), BattleFormation.Cell(4));
        Assert.Equal((1, 0), BattleFormation.Cell(5));
        Assert.Equal((1, 4), BattleFormation.Cell(9));
        Assert.Equal(20, battle.BeginInteractiveRound().Count);
        var finalEnemy = enemies[^1].Uid;
        var action = new BattleAction(allies[0].Uid, BattleActionKind.Skill, 12003, [finalEnemy]);
        var targets = battle.PreviewSkillTargets(action);
        Assert.Equal(10, targets.Select(u => u.Slot).Distinct().Count());
        Assert.Equal(finalEnemy, targets[0].Uid);
        Assert.Throws<ArgumentOutOfRangeException>(() => new Battle([.. allies, BattleUnit.Create(99, "extra")], enemies));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Battle(allies, [BattleUnit.Create(99, "invalid", team: 1, slot: 10)]));

        static BattleUnit[] Team(int team) => Enumerable.Range(0, 10)
            .Select(slot => BattleUnit.Create(team * 10 + slot, $"{team}:{slot}", team, slot, skills: [12003])).ToArray();
    }

    [Trait("TraceId", "TEST-0004")]
    [Fact]
    public void ReferenceFormula_source_is_reference()
    {
        Assert.Equal("reference", ReferenceFormula.Source);
    }

    [Trait("TraceId", "TEST-0004")]
    [Fact]
    public void ReferenceFormula_physical_non_crit_matches_reference_math()
    {
        var actor = BattleUnit.Create(1, "A", atk: 100, def: 5);
        var target = BattleUnit.Create(2, "B", team: 1, hp: 500, def: 10);
        var (damage, crit) = ReferenceFormula.Physical(actor, target, skillP32: 48, () => 0.05);
        Assert.False(crit);
        Assert.Equal(145, damage);
    }

    [Fact]
    public void AutoBattle_finishes_with_winner()
    {
        var allies = new[] { BattleUnit.Create(1, "A", team: 0, slot: 0, hp: 200, atk: 80, def: 10, intel: 10, agi: 50) };
        var enemies = new[] { BattleUnit.Create(2, "B", team: 1, slot: 0, hp: 50, atk: 5, def: 5, intel: 5, agi: 10) };
        var outcome = new Battle(allies, enemies).RunAuto(new Random(0));
        Assert.True(outcome.WinnerTeam is 0 or 1);
        Assert.NotEmpty(outcome.ActionLog);
        Assert.Equal(2, outcome.Units.Count);
    }

    [Fact]
    public void Manual_turn_queue_orders_by_agility_and_requires_current_actor()
    {
        var allies = new[]
        {
            BattleUnit.Create(1, "slow", team: 0, slot: 0, hp: 100, atk: 1, agi: 5),
            BattleUnit.Create(2, "fast", team: 0, slot: 1, hp: 100, atk: 1, agi: 20),
        };
        var enemies = new[] { BattleUnit.Create(101, "foe", team: 1, hp: 100, atk: 1, agi: 10) };
        var battle = new Battle(allies, enemies);

        var order = battle.BeginInteractiveRound();

        Assert.Equal(new[] { 2, 101, 1 }, order);
        Assert.Equal(2, battle.CurrentActor!.Uid);
        Assert.Throws<InvalidOperationException>(() =>
            battle.ExecuteAction(new BattleAction(1, Targets: new[] { 101 }), new Random(1)));
    }

    [Fact]
    public void Skill_uses_sp_hits_requested_target_and_applies_freeze()
    {
        var skill = new Qhlc.Core.Public.SkillRecord(11014, "冰封", 2, 40, 6, 1, "冰封敵人一位");
        var actor = BattleUnit.Create(1, "caster", team: 0, agi: 30, maxSp: 80, sp: 80, skills: new[] { 11014 });
        var ally = BattleUnit.Create(2, "other", team: 0, hp: 100, agi: 20);
        var foe = BattleUnit.Create(101, "target", team: 1, hp: 100, agi: 10);
        var battle = new Battle(new[] { actor, ally }, new[] { foe }, new[] { skill });
        battle.BeginInteractiveRound();

        var step = battle.ExecuteAction(
            new BattleAction(1, BattleActionKind.Skill, 11014, new[] { 101 }), new Random(1));

        var target = battle.Units.Single(u => u.Uid == 101);
        Assert.Equal(2, target.FrozenTurns);
        Assert.Equal(40, battle.Units.Single(u => u.Uid == 1).Sp);
        Assert.Equal(101, step.Hits.Single().Target);
        var rng = new Random(1);
        battle.ExecuteAction(new(2, BattleActionKind.Defend), rng);
        Assert.Empty(battle.ExecuteAction(new(101), rng).Hits);
        Assert.Equal(1, target.FrozenTurns);
        battle.BeginInteractiveRound();
        battle.ExecuteAction(new(1, BattleActionKind.Defend), rng);
        battle.ExecuteAction(new(2, BattleActionKind.Defend), rng);
        Assert.Empty(battle.ExecuteAction(new(101), rng).Hits);
        Assert.False(target.CannotAct);
    }

    [Fact]
    public void Preview_matches_multi_target_hit_order_without_spending_sp()
    {
        var caster = BattleUnit.Create(1, "caster", agi: 20, skills: [12003]);
        var battle = new Battle([caster], [BattleUnit.Create(2, "A", team: 1), BattleUnit.Create(3, "B", team: 1)],
            [new(12003, "火箭", 3, 15, 2, 3)]);
        battle.BeginInteractiveRound();
        var action = new BattleAction(1, BattleActionKind.Skill, 12003, [3]);
        Assert.Empty(battle.PreviewSkillTargets(action with { Targets = [1] }));
        var preview = battle.PreviewSkillTargets(action).Select(u => u.Uid).ToArray();
        Assert.Equal(new[] { 3, 2 }, preview);
        Assert.Equal(50, battle.Units[0].Sp);
        var step = battle.ExecuteAction(action, new Random(1));
        Assert.Equal(preview, step.Hits.Select(h => h.Target));
        Assert.Equal(35, battle.Units[0].Sp);
    }

    [Fact]
    public void Defend_reduces_next_incoming_hit()
    {
        var allies = new[] { BattleUnit.Create(1, "guard", team: 0, hp: 300, def: 10, agi: 20) };
        var enemies = new[] { BattleUnit.Create(101, "foe", team: 1, hp: 300, atk: 80, def: 10, agi: 10) };
        var battle = new Battle(allies, enemies);
        battle.BeginInteractiveRound();
        battle.ExecuteAction(new BattleAction(1, BattleActionKind.Defend), new Random(0));
        var step = battle.ExecuteAction(new BattleAction(101, Targets: new[] { 1 }), new Random(0));

        Assert.True(step.Hits.Single().Amount <= 40);
    }

    [Fact]
    public void Auto_plan_defends_when_no_foes_remain()
    {
        var actor = BattleUnit.Create(1, "ally", team: 0);
        var battle = new Battle(new[] { actor }, new[] { BattleUnit.Create(101, "foe", team: 1) });
        battle.Units.Single(u => u.Uid == 101).Hp = 0;

        var plan = battle.PlanFor(battle.Units.Single(u => u.Uid == 1));

        Assert.Equal(BattleActionKind.Defend, plan.Kind);
    }

    [Theory]
    [Trait("TraceId", "TEST-0013")]
    [Trait("TraceId", "TEST-0012")]
    [InlineData(11005, "湧泉", 2)]
    [InlineData(10003, "陷阱", 1)]
    public void Forced_motion_hits_only_the_selected_enemy_once_without_a_lasting_status(int id, string name, int family)
    {
        var row = new Qhlc.Core.Public.SkillRecord(id, name, family, 10, 1, 1);
        var caster = BattleUnit.Create(1, "caster", agi: 20, skills: [id]);
        var battle = new Battle([caster], [BattleUnit.Create(101, "other", team: 1),
            BattleUnit.Create(102, "target", team: 1, slot: 1)], [row]);
        battle.BeginInteractiveRound();

        var step = battle.ExecuteAction(new(1, BattleActionKind.Skill, id, [102]), new Random(1));

        var hit = Assert.Single(step.Hits);
        Assert.Equal(102, hit.Target);
        Assert.True(hit.Amount > 0);
        Assert.Empty(battle.Units.Single(unit => unit.Uid == 102).Statuses);
    }

    [Theory]
    [Trait("TraceId", "TEST-0011")]
    [InlineData(13002, 1)]
    [InlineData(20027, 3)]
    [InlineData(20048, 3)]
    public void Whirlwind_holds_each_target_until_the_last_round(int id, int count)
    {
        var row = new Qhlc.Core.Public.SkillRecord(id, "旋風", 4, 10, 1, count);
        var caster = BattleUnit.Create(1, "caster", agi: 20, skills: [id]);
        var foes = Enumerable.Range(0, 3).Select(i => BattleUnit.Create(101 + i, "target", team: 1, slot: i)).ToArray();
        var battle = new Battle([caster], foes, [row]);
        var rng = new Random(1);
        battle.BeginInteractiveRound();
        battle.ExecuteAction(new(1, BattleActionKind.Skill, id, [101]), rng);
        var targets = battle.Units.Skip(1).Take(count).ToArray();
        Assert.All(battle.Units.Skip(1 + count), unit => Assert.False(unit.CannotAct));
        for (var turns = BattleStatus.Duration(BattleStatus.Whirlwind); turns > 0; turns--)
        {
            foreach (var target in targets)
            {
                Assert.True(target.CannotAct);
                Assert.Equal(turns, target.Statuses[BattleStatus.Whirlwind]);
            }
            while (battle.CurrentActor is { } actor)
                battle.ExecuteAction(new(actor.Uid, BattleActionKind.Defend), rng);
            if (turns > 1) battle.BeginInteractiveRound();
        }
        Assert.All(targets, unit => Assert.False(unit.CannotAct));
    }

    [Fact]
    public void Status_skill_ticks_damage_and_expires_at_round_end()
    {
        var skill = new Qhlc.Core.Public.SkillRecord(14015, "施毒", 5, 25, 4, 1, "使敵人中毒");
        var actor = BattleUnit.Create(1, "caster", team: 0, agi: 20, maxSp: 80, sp: 80, skills: new[] { 14015 });
        var foe = BattleUnit.Create(101, "target", team: 1, hp: 100, agi: 10);
        var battle = new Battle(new[] { actor }, new[] { foe }, new[] { skill });
        battle.BeginInteractiveRound();

        battle.ExecuteAction(new BattleAction(1, BattleActionKind.Skill, 14015, new[] { 101 }), new Random(1));
        Assert.Equal(3, battle.Units.Single(u => u.Uid == 101).Statuses[5]);

        var endStep = battle.ExecuteAction(new BattleAction(101, BattleActionKind.Defend), new Random(1));

        Assert.Equal(90, battle.Units.Single(u => u.Uid == 101).Hp);
        Assert.Equal(2, battle.Units.Single(u => u.Uid == 101).Statuses[5]);
        Assert.Empty(endStep.Hits);
        Assert.Equal(101, endStep.RoundEndHits.Single().Target);
        Assert.Equal(endStep.Message, battle.CreateOutcome().ActionLog.Last());
        for (int i = 0; i < 3; i++)
        {
            battle.BeginInteractiveRound();
            battle.ExecuteAction(new(1, BattleActionKind.Defend), new Random(1));
            battle.ExecuteAction(new(101, BattleActionKind.Defend), new Random(1));
        }
        Assert.Empty(battle.Units.Last().Statuses);
        Assert.Equal(70, battle.Units.Last().Hp);
    }

    [Fact]
    public void Skill_table_classifies_common_heal_sp_status_and_damage_skills()
    {
        var rows = new[]
        {
            new Qhlc.Core.Public.SkillRecord(11010, "全治療術", 2, 42, 5, 1, "治療我方"),
            new Qhlc.Core.Public.SkillRecord(11009, "全回魔術", 2, 40, 5, 1, "回魔我方"),
            new Qhlc.Core.Public.SkillRecord(14021, "混亂", 5, 25, 4, 1, "使敵方混亂"),
            new Qhlc.Core.Public.SkillRecord(12004, "火球", 3, 22, 3, 1, "攻擊敵人"),
        };

        var effects = BattleSkill.Supported(rows).ToDictionary(s => s.Row.Id, s => s.Effect);

        Assert.Equal(SkillEffect.Heal, effects[11010]);
        Assert.Equal(SkillEffect.RestoreSp, effects[11009]);
        Assert.Equal(SkillEffect.Status, effects[14021]);
        Assert.Equal(SkillEffect.Damage, effects[12004]);
    }

    [Theory]
    [InlineData(14014, "解毒", 5)]
    [InlineData(11015, "融冰", 0)]
    [InlineData(14022, "解混亂", 6)]
    [InlineData(14007, "解昏睡", 4)]
    public void Cleanse_removes_only_the_named_status_and_preserves_guard(int skillId, string name, int status)
    {
        var caster = BattleUnit.Create(1, "caster", agi: 20, skills: [skillId]);
        var ally = BattleUnit.Create(2, "target");
        ally.Statuses[status] = 2;
        ally.Statuses[3] = 2;
        ally.Statuses[BattleStatus.Guard] = 2;
        var battle = new Battle([caster, ally], [BattleUnit.Create(101, "foe", team: 1)],
            [new(skillId, name, 5, 8, 4, 1)]);
        battle.BeginInteractiveRound();
        var action = battle.PlanFor(battle.CurrentActor!);
        Assert.Equal(skillId, action.SkillId);
        var target = Assert.Single(battle.PreviewSkillTargets(action));
        Assert.Equal(2, target.Uid);
        battle.ExecuteAction(action, new Random(0));
        Assert.DoesNotContain(status, target.Statuses.Keys);
        Assert.Contains(3, target.Statuses.Keys);
        Assert.Contains(BattleStatus.Guard, target.Statuses.Keys);
        Assert.False(battle.Skills[skillId].CanTarget(battle.Units[0], target));
    }

    [Theory]
    [InlineData(11002, "冰牆")]
    [InlineData(10010, "結界")]
    [InlineData(10031, "金鐘罩")]
    public void Cleanse_preserves_guard_while_enemy_dispel_removes_only_guard(int guardId, string name)
    {
        var ally = BattleUnit.Create(1, "ally", agi: 30, skills: [guardId]);
        var healer = BattleUnit.Create(2, "healer", agi: 20, skills: [11012]);
        var enemy = BattleUnit.Create(101, "enemy", team: 1, skills: [10009]);
        ally.Statuses[5] = 3;
        var battle = new Battle([ally, healer], [enemy], [new(guardId, name, 2, 11, 2, 1),
            new(11012, "狀態解除", 2, 15, 6, 1), new(10009, "解結界", 1, 10, 5, 1)]);
        var rng = new Random(0);
        battle.BeginInteractiveRound();
        var target = battle.Units[0];
        battle.ExecuteAction(new(1, BattleActionKind.Skill, guardId, [1]), rng);
        Assert.Equal(3, target.Statuses[BattleStatus.Guard]);
        Assert.Equal(name, target.StatusName(BattleStatus.Guard));
        battle.ExecuteAction(new(2, BattleActionKind.Skill, 11012, [1]), rng);
        Assert.Equal(BattleStatus.Guard, Assert.Single(target.Statuses).Key);
        Assert.Equal(guardId == 11002, target.HasIceWall);
        Assert.Equal(guardId == 10010, target.HasBoundary);
        Assert.Equal(guardId == 10031, target.HasGoldShield);
        Assert.False(battle.Skills[11012].CanTarget(healer, target));
        target.Statuses[6] = 3;
        battle.ExecuteAction(new(101, BattleActionKind.Skill, 10009, [1]), rng);
        Assert.Equal(6, Assert.Single(target.Statuses).Key);
        Assert.False(target.HasIceWall);
        Assert.False(target.HasBoundary);
        Assert.False(target.HasGoldShield);
    }

    [Fact]
    public void Gold_shield_blocks_only_its_recipient_until_the_third_round_ends()
    {
        var caster = BattleUnit.Create(1, "caster", agi: 30, skills: [10031]);
        var ally = BattleUnit.Create(2, "ally", slot: 1, agi: 10);
        var enemy = BattleUnit.Create(101, "enemy", team: 1, agi: 20, intel: 35, skills: [10024, 23009]);
        var battle = new Battle([caster, ally], [enemy], [new(10031, "金鐘罩", 1, 10, 1, 1),
            new(10024, "橫掃千軍", 1, 5, 5, 5), new(23009, "confuse", 1, 5, 5, 1)]);
        var target = battle.Units[1];
        var rng = new Random(1);
        for (var round = 1; round <= 4; round++)
        {
            battle.BeginInteractiveRound();
            if (round == 1)
            {
                var applied = battle.ExecuteAction(new(1, BattleActionKind.Skill, 10031, [2]), rng);
                Assert.Equal("金鐘罩", Assert.Single(applied.Hits).Status);
            }
            else battle.ExecuteAction(new(1, BattleActionKind.Defend), rng);

            Assert.Equal(round <= 3, target.HasGoldShield);
            BattleAction attack = round switch
            {
                2 => new(101, BattleActionKind.Skill, 10024, [2]),
                3 => new(101, BattleActionKind.Skill, 23009, [2]),
                _ => new(101, Targets: [2]),
            };
            var hits = battle.ExecuteAction(attack, rng).Hits;
            var hit = Assert.Single(hits, h => h.Target == 2);
            if (round == 2) Assert.Contains(hits, h => h.Target == 1 && h.Amount > 0);
            if (round <= 3)
            {
                Assert.Equal(HitKind.Block, hit.Kind);
                Assert.Equal(0, hit.Amount);
                Assert.Equal(target.MaxHp, target.Hp);
                Assert.False(target.CannotAct);
            }
            else Assert.True(hit.Amount > 0);
            battle.ExecuteAction(new(2, BattleActionKind.Defend), rng);
        }
    }

    [Fact]
    public void Replacing_gold_shield_with_ice_wall_restores_normal_guard_damage()
    {
        var caster = BattleUnit.Create(1, "caster", agi: 30, skills: [10031]);
        var ally = BattleUnit.Create(2, "ally", slot: 1, agi: 20, skills: [11002]);
        var enemy = BattleUnit.Create(101, "enemy", team: 1, agi: 10, skills: [13010]);
        var battle = new Battle([caster, ally], [enemy], [new(10031, "金鐘罩", 1, 10, 1, 1),
            new(11002, "冰牆", 2, 10, 1, 1), new(13010, "連擊", 4, 5, 5, 1)]);
        var rng = new Random(1);
        battle.BeginInteractiveRound();
        battle.ExecuteAction(new(1, BattleActionKind.Skill, 10031, [2]), rng);
        battle.ExecuteAction(new(2, BattleActionKind.Defend), rng);
        var combo = new BattleAction(101, BattleActionKind.Skill, 13010, [2]);
        Assert.Equal(HitKind.Block, Assert.Single(battle.ExecuteAction(combo, rng).Hits).Kind);
        battle.BeginInteractiveRound();
        battle.ExecuteAction(new(1, BattleActionKind.Defend), rng);
        battle.ExecuteAction(new(2, BattleActionKind.Skill, 11002, [2]), rng);
        Assert.True(battle.Units[1].HasIceWall);
        Assert.False(battle.Units[1].HasGoldShield);
        var hits = battle.ExecuteAction(combo, rng).Hits;
        Assert.Equal(2, hits.Count);
        Assert.All(hits, hit => Assert.True(hit.Amount > 0));
    }

    [Fact]
    public void Roots_blocks_turns_until_expiry_without_direct_damage()
    {
        var battle = new Battle([BattleUnit.Create(1, "caster", agi: 20, skills: [10004])],
            [BattleUnit.Create(2, "target", team: 1)], [new(10004, "樹精", 1, 18, 5, 1)]);
        var target = battle.Units[1];
        var rng = new Random(0);
        battle.BeginInteractiveRound();
        var cast = battle.ExecuteAction(new(1, BattleActionKind.Skill, 10004, [2]), rng);
        Assert.Equal(0, Assert.Single(cast.Hits).Amount);

        for (var i = 0; i < BattleStatus.Duration(BattleStatus.Roots); i++)
        {
            if (i > 0)
            {
                battle.BeginInteractiveRound();
                battle.ExecuteAction(new(1, BattleActionKind.Defend), rng);
            }
            Assert.True(target.CannotAct);
            var blocked = battle.ExecuteAction(new(2, Targets: [1]), rng);
            Assert.Empty(blocked.Hits);
            Assert.Equal(5, Assert.Single(blocked.RoundEndHits).Amount);
        }
        Assert.False(target.CannotAct);
        Assert.DoesNotContain(BattleStatus.Roots, target.Statuses.Keys);
    }

    [Fact]
    public void Guard_and_weaken_change_direct_hit_reference_damage()
    {
        var battle = new Battle([BattleUnit.Create(1, "caster", agi: 30, skills: [13011])],
            [BattleUnit.Create(2, "attacker", team: 1, atk: 100, intel: 100)], [new(13011, "縮小術", 4, 33, 5, 1)]);
        var actor = battle.Units[1];
        var target = battle.Units[0];
        target.Statuses[BattleStatus.Guard] = 3;
        var rng = new Random(0);
        battle.BeginInteractiveRound();
        battle.ExecuteAction(new(1, BattleActionKind.Skill, 13011, [2]), rng);
        Assert.Equal(3, actor.Statuses[BattleStatus.Weaken]);
        Assert.Equal(76, ReferenceFormula.Physical(actor, target, 48, () => 0.99).Damage);
        Assert.Equal(66, ReferenceFormula.Magical(actor, target, 48, () => 0.99).Damage);
        battle.ExecuteAction(new(2, BattleActionKind.Defend), rng);
        for (var round = 0; round < 2; round++)
        {
            battle.BeginInteractiveRound();
            battle.ExecuteAction(new(1, BattleActionKind.Defend), rng);
            battle.ExecuteAction(new(2, BattleActionKind.Defend), rng);
        }
        Assert.Empty(actor.Statuses);
        Assert.Empty(target.Statuses);
        battle.BeginInteractiveRound();
        Assert.Equal(145, ReferenceFormula.Physical(actor, target, 48, () => 0.99).Damage);
    }
}
