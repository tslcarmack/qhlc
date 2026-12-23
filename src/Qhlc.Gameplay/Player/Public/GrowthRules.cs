using System.Text.Json;

namespace Qhlc.Player.Public;

/// <summary>剧情主角的等级曲线和初始技能。由嵌入的制作配置提供，独立于 NPC 原表。</summary>
internal sealed record GrowthRules(int LevelCap, int FirstLevelXp, int ExtraXpPerLevel,
    int PointsPerLevel, int SkillPointsPerLevel, int VictoryXp, int VictoryCoins,
    int BaseHp, int BaseSp, int HpPerLevel, int SpPerLevel, int HpPerVitality, int SpPerEnergy,
    int BaseAttack, int BaseIntellect, int BaseDefense, int BaseAgility, Dictionary<string, int> StarterSkills)
{
    internal static GrowthRules Default { get; } = Load();

    private static GrowthRules Load()
    {
        using var data = typeof(GrowthRules).Assembly.GetManifestResourceStream("Qhlc.Player.hero.json")
            ?? throw new InvalidDataException("缺少主角成长表");
        var rules = JsonSerializer.Deserialize<GrowthRules>(data) ?? throw new InvalidDataException("成长表为空");
        if (rules.LevelCap is < 2 or > 1000 || rules.FirstLevelXp <= 0 || rules.ExtraXpPerLevel < 0 ||
            rules.PointsPerLevel <= 0 || rules.SkillPointsPerLevel <= 0 || rules.VictoryXp <= 0 ||
            rules.VictoryCoins < 0 || rules.BaseHp <= 0 || rules.BaseSp <= 0 ||
            rules.StarterSkills == null || Enum.GetNames<HeroElement>().Any(e => rules.StarterSkills.GetValueOrDefault(e) <= 0))
            throw new InvalidDataException("成长表中的等级、奖励或四系初始技能无效");
        return rules;
    }

    internal int Next(int level) => checked(FirstLevelXp + (level - 1) * ExtraXpPerLevel);
}
