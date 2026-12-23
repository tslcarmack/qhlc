using Qhlc.Combat.Public;
using Qhlc.Core.Public;
using Qhlc.Inventory.Public;
using Qhlc.Player.Public;

namespace Qhlc.Integration.Tests;

/// <summary>用真实回合和装备接口验证剧情成长，不依赖外部素材。</summary>
[Trait("TraceId", "TEST-0014")]
public class HeroGrowthTests
{
    private static PlayerCharacter Hero(HeroElement element = HeroElement.Fire) =>
        new(1, "子衡", 2000, new HeroGrowth(element), new StubEquipCatalog());

    private static BattleEncounter Encounter(PlayerCharacter hero)
    {
        var enemy = new NpcCharacter(2, "山贼", 2000, new(1, 1, 2, 2, 2, 1, 1, 1, 0), new StubEquipCatalog());
        SkillRecord[] rows = [new(hero.Growth!.StarterSkill, "入门", 1, 1, 1, 1), new(10002, "其他", 1, 1, 1, 1)];
        return new(new Party(hero, []), [enemy], rows, [[10002]], [[]], true);
    }

    [Theory]
    [InlineData(HeroElement.Earth, 10001)]
    [InlineData(HeroElement.Water, 11001)]
    [InlineData(HeroElement.Fire, 12001)]
    [InlineData(HeroElement.Wind, 13001)]
    public void FirstWinGrantsOnceAndUsesTheHeroLoadout(HeroElement element, int skill)
    {
        var hero = Hero(element);
        var encounter = Encounter(hero);
        var leader = encounter.Battle.Units.Single(u => u.Leader);
        Assert.Equal((int)element, leader.Element);
        Assert.Equal(skill, Assert.Single(leader.Skills));
        encounter.Battle.BeginInteractiveRound();
        encounter.Battle.ExecuteAction(new(leader.Uid), new Random(2));
        Assert.Equal(0, encounter.Complete().WinnerTeam);
        encounter.Complete();
        Assert.Equal(new VictoryReward(60, 20, 1), encounter.Reward);
        var growth = hero.Growth!;
        Assert.Equal((2, 0, 3, 1, 20), (growth.Level, growth.Experience, growth.FreePoints, growth.SkillPoints, growth.Coins));
    }

    [Fact]
    public void DefeatAndEscapeDoNotAward()
    {
        var hero = Hero();
        var fight = Encounter(hero);
        fight.Battle.BeginInteractiveRound();
        fight.Battle.ExecuteAction(new(fight.Battle.CurrentActor!.Uid, BattleActionKind.Flee), new Random(1));
        Assert.Equal("fled", fight.Complete().EndReason);
        hero.SetCurrentVitals(0, 0);
        Assert.Equal(1, Encounter(hero).Complete().WinnerTeam);
        Assert.Equal((0, 0, 1), (hero.Growth!.Coins, hero.Growth.Experience, hero.Growth.Level));
    }

    [Fact]
    public void PreviewIsPureAndCommitPreservesEquipmentAndDamage()
    {
        var hero = Hero();
        hero.RewardVictory(3);
        Assert.Equal((3, 30), (hero.Growth!.Level, hero.Growth.Experience));
        Assert.True(hero.TryEquip(9100, out _));
        hero.SetCurrentVitals(55, 10);
        var before = hero.EffectiveStats();
        StatPoints spent = new(1, 1, 1, 1, 1, 1);
        var preview = hero.Preview(spent);
        Assert.Equal(before, hero.EffectiveStats());
        Assert.Equal((65, 16, before.MaxHp + 10, before.Atk + 1, before.Intel + 1, before.Def + 1, before.Agi + 1),
            (preview.Hp, preview.Sp, preview.MaxHp, preview.Atk, preview.Intel, preview.Def, preview.Agi));
        Assert.False(hero.TryAllocate(spent with { Strength = int.MaxValue }));
        Assert.True(hero.TryAllocate(spent));
        Assert.False(hero.TryAllocate(default));
        Assert.Equal(preview, hero.EffectiveStats());
        Assert.Equal(0, hero.Growth.FreePoints);
    }

    [Fact]
    public void MaxLevelClampsAndInvalidStateIsRejected()
    {
        var hero = Hero();
        hero.RewardVictory(10000);
        Assert.Equal(100, hero.Growth!.Level);
        Assert.Equal(0, hero.RewardVictory(1).Experience);
        Assert.Equal(0, hero.Growth.Experience);
        Assert.Throws<InvalidDataException>(() => new HeroGrowth((HeroElement)0));
        Assert.Throws<InvalidDataException>(() => new HeroGrowth(HeroElement.Water, 1, 60));
        Assert.Throws<InvalidDataException>(() => new HeroGrowth(HeroElement.Fire, spent: new(0, 1, 0, 0, 0, 0)));
    }
}
