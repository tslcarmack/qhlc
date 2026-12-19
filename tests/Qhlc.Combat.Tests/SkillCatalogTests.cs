using Qhlc.Combat.Public;
using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;
using Qhlc.Core.Public;

namespace Qhlc.Combat.Tests;

public class SkillCatalogTests
{
    [Fact]
    public void All_offline_casts_preview_and_resolve_on_real_rows()
    {
        var root = NtsPaths.ResolveAssetsRoot();
        if (!File.Exists(Path.Combine(NtsPaths.DataDirectory(root), "Skill.Dat"))) return;
        var rows = SkillTable.Load(root);
        Assert.Equal(352, rows.Count);
        Assert.DoesNotContain(rows, r => SkillCatalog.Default.Usage(r) == SkillUse.Unknown);
        var available = rows.Where(r => SkillCatalog.Default.Usage(r) is SkillUse.Active or SkillUse.Random).ToArray();
        Assert.Equal(299, available.Length);
        foreach (var row in available)
        {
            var caster = BattleUnit.Create(1, "caster", agi: 100, maxSp: 500, skills: [row.Id]);
            var ally = BattleUnit.Create(2, "ally", slot: 1, sp: 1);
            ally.Hp = 30;
            foreach (int status in new[] { BattleStatus.Frozen, BattleStatus.Sleep, BattleStatus.Poison, BattleStatus.Confusion })
                ally.Statuses[status] = 3;
            var fallen = BattleUnit.Create(3, "fallen", slot: 2);
            fallen.Hp = 0;
            var enemy = BattleUnit.Create(4, "enemy", team: 1, hp: 500);
            if (row.Id is 10009 or 10014 or 20007)
                foreach (var id in new[] { BattleStatus.Guard, BattleStatus.Mirror, BattleStatus.Protect }) enemy.Statuses[id] = 3;
            var battle = new Battle([caster, ally, fallen], [enemy], rows, selection: new Random(13));
            battle.BeginInteractiveRound();
            var cast = new BattleAction(1, BattleActionKind.Skill, row.Id);
            var preview = battle.PreviewSkillTargets(cast);
            Assert.True(preview.Count > 0, $"No targets for {row.Id}");
            Assert.Equal(500, battle.Units[0].Sp);
            var step = battle.ExecuteAction(cast, new Random(1));
            Assert.True(step.Hits.Count > 0, $"No hits for {row.Id}");
            Assert.Equal(500 - row.Mp, battle.Units[0].Sp);
            Assert.All(battle.Units, u => { Assert.InRange(u.Hp, 0, u.MaxHp); Assert.InRange(u.Sp, 0, u.MaxSp); });
        }
    }

    [Theory]
    [InlineData(23004, HitKind.Sp)]
    [InlineData(23009, HitKind.Applied)]
    [InlineData(13010, HitKind.Damage)]
    public void Composite_strikes_emit_ordered_hits_and_spend_once(int id, HitKind second)
    {
        var battle = Create(id);
        var step = battle.ExecuteAction(new(1, BattleActionKind.Skill, id, [2]), new Random(1));
        Assert.Equal(new[] { HitKind.Damage, second }, step.Hits.Select(h => h.Kind));
        Assert.Equal(42, battle.Units[0].Sp);
        if (second == HitKind.Sp) Assert.Equal(50 + step.Hits[1].SpDelta, battle.Units[1].Sp);
    }

    [Fact]
    public void Mirror_intercepts_followup_and_does_not_reflect_twice()
    {
        var battle = Create(23009);
        foreach (var unit in battle.Units) unit.Statuses[BattleStatus.Mirror] = 2;
        var step = battle.ExecuteAction(new(1, BattleActionKind.Skill, 23009, [2]), new Random(2));
        var hit = Assert.Single(step.Hits);
        Assert.Equal(HitKind.Reflect, hit.Kind);
        Assert.Equal(2, hit.MirrorOwnerId);
        Assert.Equal(1, hit.Target);
        Assert.Equal(100, battle.Units[1].Hp);
    }

    [Fact]
    public void Pure_river_restores_both_resources_and_caps_each()
    {
        var battle = Create(11004);
        battle.Units[0].Hp = 99;
        var step = battle.ExecuteAction(new(1, BattleActionKind.Skill, 11004, [1]), new Random(1));
        Assert.Equal(new[] { HitKind.Heal, HitKind.Sp }, step.Hits.Select(h => h.Kind));
        Assert.Equal(-1, step.Hits[0].Amount);
        Assert.InRange(step.Hits[1].SpDelta, 1, 8);
    }

    private static Battle Create(int id)
    {
        var battle = new Battle([BattleUnit.Create(1, "one", agi: 20, skills: [id])],
            [BattleUnit.Create(2, "two", team: 1)], [new SkillRecord(id, "renamed", 1, 8, 20, 1)]);
        battle.BeginInteractiveRound();
        return battle;
    }

    [Fact]
    public void Second_wind_revives_only_once_even_during_a_double_hit()
    {
        var battle = new Battle([BattleUnit.Create(1, "attacker", atk: 500, skills: [13010])],
            [BattleUnit.Create(2, "defender", team: 1, skills: [22008])], [new(13010, "double", 4, 10, 20, 1)]);
        battle.BeginInteractiveRound();
        var hits = battle.ExecuteAction(new(1, BattleActionKind.Skill, 13010, [2]), new Random(0)).Hits;
        Assert.Equal(new[] { HitKind.Damage, HitKind.Revive, HitKind.Damage }, hits.Select(h => h.Kind));
        Assert.Equal(new[] { 100, -33, 33 }, hits.Select(h => h.Amount));
        Assert.True(battle.IsFinished);
    }

    [Theory]
    [InlineData(BattleActionKind.Attack)]
    [InlineData(BattleActionKind.Skill)]
    public void Resistance_applies_to_physical_strikes(BattleActionKind kind)
    {
        var battle = new Battle([BattleUnit.Create(1, "defender", skills: [14057])],
            [BattleUnit.Create(2, "attacker", team: 1, agi: 20, atk: 50, skills: [13001])], [new(13001, "strike", 4, 0, 1, 1)]);
        battle.BeginInteractiveRound();
        var action = new BattleAction(2, kind, kind == BattleActionKind.Skill ? 13001 : null, [1]);
        var hit = Assert.Single(battle.ExecuteAction(action, new Random(0)).Hits);
        var raw = ReferenceFormula.Physical(battle.Units[1], battle.Units[0], 1, () => 0.99);
        Assert.Equal(raw.Damage / 2, hit.Amount);
    }

    [Fact]
    public void External_effect_can_be_composed_without_changing_battle_or_catalog()
    {
        using var json = new MemoryStream("""
            {"Active":[{"ids":[90001],"effects":["damage","tax"]}],"Passive":[],"Triggered":[],"Utility":[],"Command":[],"Random":[]}
            """u8.ToArray());
        var catalog = new SkillCatalog(json, new Dictionary<string, ISkillEffect> { ["tax"] = new Tax() });
        var battle = new Battle([BattleUnit.Create(1, "a", skills: [90001])], [BattleUnit.Create(2, "b", team: 1)],
            [new(90001, "test", 0, 7, 0, 1)], catalog);
        battle.BeginInteractiveRound();
        var step = battle.ExecuteAction(new(1, BattleActionKind.Skill, 90001, [2]), new Random(1));
        Assert.Equal(-3, step.Hits[1].SpDelta);
        Assert.Equal(47, battle.Units[1].Sp);
    }

    private sealed class Tax : ISkillEffect
    {
        public SkillEffect Kind => SkillEffect.BurnSp;
        public bool CanTarget(BattleUnit actor, BattleUnit target) => actor.Team != target.Team && target.IsAlive;
        public void Apply(EffectContext context) => context.ChangeSp(context.Target, -3);
    }
}
