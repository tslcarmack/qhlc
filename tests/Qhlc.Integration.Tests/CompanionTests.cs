using System.Text.Json;
using System.Text.Json.Nodes;
using Qhlc.Combat.Public;
using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;
using Qhlc.Inventory.Public;
using Qhlc.Player.Public;
using Qhlc.Save.Public;

namespace Qhlc.Integration.Tests;

/// <summary>从武将原表、招降回合到存档的剧情集成验证。</summary>
[Trait("TraceId", "TEST-0018")]
public sealed class CompanionTests
{
    private readonly StubEquipCatalog _catalog = new();
    private static string Assets => NtsPaths.ResolveAssetsRoot();

    private PlayerCharacter Hero(int level = 9) =>
        new(1, "云岫", 2000, new HeroGrowth(HeroElement.Fire, level), _catalog);

    private NpcCharacter Officer(int id) =>
        CompanionProfile.All[id].Create(_catalog);

    private BattleEncounter Duel(PlayerCharacter hero) =>
        new(new(hero, []), [Officer(12049)], SkillTable.Load(Assets), [[]], [[]], duelId: 12049);

    [Fact]
    public void OfficersHaveUsableModelsAndActiveSkills()
    {
        var rows = BattleSkill.Supported(SkillTable.Load(Assets)).ToDictionary(s => s.Row.Id);
        foreach (var profile in CompanionProfile.All.Values)
        {
            var actor = Officer(profile.Id);
            var animator = new ActorAnimator();
            animator.NotifyFacing(4);
            animator.Tick(0, actor);
            Assert.True(animator.TryGetFrame(Assets, actor, out var frame, out _, out _), profile.Name);
            Assert.True(animator.LastFrameUsedNpcWholeImage && frame.Width > 1 && frame.Height > 1);
            Assert.All(profile.Skills, id => Assert.True(rows[id].Row.Mp <= profile.Sp));
        }
    }

    private static void ReachHeroTurn(Battle battle)
    {
        if (battle.CurrentActor == null) battle.BeginInteractiveRound();
        if (battle.CurrentActor is { Team: 1 } foe)
        {
            Assert.Null(battle.DuelChoice());
            battle.ExecuteAction(battle.PlanFor(foe), new Random(5));
            if (battle.CurrentActor == null) battle.BeginInteractiveRound();
        }
        Assert.True(battle.CurrentActor!.Leader);
    }

    [Fact]
    public void DuelValidatesEachTurnAndCommitsOnlyOnce()
    {
        var hero = Hero();
        var fight = Duel(hero);
        var roster = hero.Growth!.Companions;
        var battle = fight.Battle;
        var random = new Random(5);
        ReachHeroTurn(battle);
        var choice = battle.DuelChoice()!;
        Assert.Equal(BattleActionKind.Restrain, choice.Kind);
        battle.ExecuteAction(choice with { Kind = BattleActionKind.Capture }, random);
        battle.ExecuteAction(choice with { Targets = [choice.Actor] }, random);
        Assert.Equal(choice.Actor, battle.CurrentActor!.Uid);
        for (int i = 0; i < 2; i++)
        {
            battle.ExecuteAction(battle.DuelChoice()!, random);
            ReachHeroTurn(battle);
        }
        var capture = battle.DuelChoice()!;
        Assert.Equal(BattleActionKind.Capture, capture.Kind);
        battle.ExecuteAction(capture, random);
        Assert.Empty(roster.Known);
        Assert.Equal("recruited", fight.Complete().EndReason);
        var xp = hero.Growth.Experience;
        fight.Complete();
        Assert.Equal(xp, hero.Growth.Experience);
        Assert.Equal(12049, Assert.Single(roster.Known));
        Assert.Throws<InvalidOperationException>(() => Duel(hero));
    }

    [Fact]
    public void EscapeAndOrdinaryVictoryDoNotRecruit()
    {
        var hero = Hero();
        var duel = Duel(hero);
        ReachHeroTurn(duel.Battle);
        duel.Battle.ExecuteAction(new(duel.Battle.CurrentActor!.Uid, BattleActionKind.Flee), new Random(1));
        Assert.Equal("fled", duel.Complete().EndReason);
        var next = Duel(hero);
        next.Battle.Units.Single(u => u.Team == 1).Hp = 1;
        next.Battle.RunAuto(new Random(1));
        Assert.Equal(0, next.Complete().WinnerTeam);
        Assert.Empty(hero.Growth!.Companions.Known);
    }

    [Fact]
    public void KnownElementsDoNotDependOnFormation()
    {
        var hero = Hero();
        var growth = hero.Growth!;
        var roster = growth.Companions;
        Assert.False(Hero(5).Growth!.Companions.Recruit(14096, RecruitRoute.Invite));
        Assert.True(Hero(6).Growth!.Companions.Recruit(14096, RecruitRoute.Invite));
        Assert.False(Hero(8).Growth!.Companions.Eligible(12049, RecruitRoute.Duel));
        Assert.False(roster.Recruit(12049, RecruitRoute.Invite));
        Assert.Equal(StudyBlock.Element, growth.PlanSkills().Check(11001));
        Assert.True(roster.Recruit(14096, RecruitRoute.Invite));
        Assert.False(roster.Recruit(14096, RecruitRoute.Invite));
        var draft = growth.PlanSkills();
        Assert.True(draft.Study(11001));
        growth.CommitSkills(draft);
        Assert.True(roster.TryDeploy([14096]));
        Assert.True(roster.TryDeploy([]));
        var save = CampaignSave.Capture(2, hero, new());
        var restored = save.Restore(1, 2000, _catalog).Hero.Growth!;
        Assert.Equal(1, restored.SkillRanks[11001]);
        Assert.Equal(6, restored.SkillPoints);
        Assert.Empty(restored.Companions.Deployed);
        foreach (var invalid in new[] { save with { Companions = null }, save with { Companions = [] },
            save with { Companions = [14096, 14096] }, save with { Deployed = [12049] },
            save with { Companions = [999999] }, save with { Deployed = null } })
            Assert.Throws<InvalidDataException>(() => invalid.Restore(1, 2000, _catalog));
    }

    [Fact]
    public void DeploymentPreservesOrderAndLimitsBondToMatchingPair()
    {
        var hero = Hero();
        var roster = hero.Growth!.Companions;
        foreach (var profile in CompanionProfile.All.Values)
            Assert.True(roster.Recruit(profile.Id, profile.Route));
        int[] lineup = [14106, 14096, 12049, 14105];
        Assert.True(roster.TryDeploy(lineup));
        Assert.False(roster.TryDeploy([14096, 14123]));
        Assert.False(roster.TryDeploy([12049, 12049]));
        Assert.False(roster.TryDeploy([.. lineup, 14123]));
        Assert.False(roster.TryDeploy([999999]));
        Assert.Equal(lineup, roster.Deployed);
        var save = CampaignSave.Capture(2, hero, new());
        var restored = save.Restore(1, 2000, _catalog).Hero;
        Assert.Equal(lineup, restored.Growth!.Companions.Deployed);
        var party = new Party(restored, lineup.Select(Officer).ToArray());
        var rows = SkillTable.Load(Assets);
        var fight = new BattleEncounter(party, [Officer(14123)], rows, [[]], [[]]);
        var allies = fight.Battle.Units.Where(u => u.Team == 0).ToArray();
        Assert.Equal(5, allies.Length);
        Assert.Equal(restored.EffectiveStats().Atk + CompanionRoster.BondBonus, allies[0].Atk);
        for (int slot = 1; slot < allies.Length; slot++)
        {
            var profile = CompanionProfile.All[lineup[slot - 1]];
            var bonus = profile.Element == HeroElement.Fire ? CompanionRoster.BondBonus : 0;
            Assert.Equal(profile.Name, allies[slot].Name);
            Assert.Equal(profile.Skills, allies[slot].Skills);
            Assert.Equal(profile.Attack + bonus, allies[slot].Atk);
            Assert.Equal(profile.Intellect + bonus, allies[slot].Intel);
            Assert.Equal(slot, allies[slot].Slot);
        }
        Assert.True(restored.Growth.Companions.TryDeploy([14123]));
        Assert.Throws<InvalidOperationException>(() => new BattleEncounter(party, [Officer(12049)], rows, [[]], [[]]));
        var unbonded = new BattleEncounter(new(restored, [Officer(14123)]), [Officer(12049)], rows, [[]], [[]]);
        Assert.Equal(restored.EffectiveStats().Atk, unbonded.Battle.Units[0].Atk);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void LegacyWithoutRosterKeepsProgress(int version)
    {
        var folder = Directory.CreateTempSubdirectory("qhlc-roster-");
        try
        {
            var hero = Hero();
            var draft = hero.Growth!.PlanSkills();
            Assert.True(draft.Study(12002));
            hero.Growth.CommitSkills(draft);
            var save = CampaignSave.Capture(2, hero, new()) with { Version = version };
            var json = JsonSerializer.SerializeToNode(save)!.AsObject();
            json.Remove("Companions");
            json.Remove("Deployed");
            if (version < 3)
            {
                json.Remove("SkillRanks");
                json.Remove("Loadout");
            }
            var slot = Path.Combine(folder.FullName, "legacy.json");
            File.WriteAllText(slot, json.ToJsonString());
            var store = new CampaignStore(slot);
            var restored = store.Read(s => s.Restore(1, 2000, _catalog)).Hero.Growth!;
            Assert.Empty(restored.Companions.Known);
            Assert.Equal(version == 3, restored.Loadout.Contains(12002));
            Assert.Equal(json.ToJsonString(), File.ReadAllText(slot));
        }
        finally { folder.Delete(true); }
    }
}
