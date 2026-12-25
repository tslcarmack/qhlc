namespace Qhlc.Player.Public;

/// <summary>剧情角色的本命属性，编号用于存档，与历史阵营无关。</summary>
public enum HeroElement { Earth = 1, Water, Fire, Wind }

/// <summary>玩家已投入的六维点数，不含装备和默认值。空值表示未加点。</summary>
public readonly record struct StatPoints(int Strength, int Intellect, int Vitality, int Energy, int Defense, int Agility)
{
    public long Total => (long)Strength + Intellect + Vitality + Energy + Defense + Agility;
    internal bool Includes(StatPoints old) => Strength >= old.Strength && Intellect >= old.Intellect &&
        Vitality >= old.Vitality && Energy >= old.Energy && Defense >= old.Defense && Agility >= old.Agility;
}

/// <summary>战斗结果页显示的实际增量。满级时经验增量为零。</summary>
public readonly record struct VictoryReward(int Experience, int Coins, int Levels);

/// <summary>仅由剧情主角持有。按等级推导点数预算，读档时不信任额外的可用点数。</summary>
public sealed class HeroGrowth
{
    private static GrowthRules Rules => GrowthRules.Default;

    public HeroElement Element { get; }
    public int Level { get; private set; }
    /// <summary>本级经验，不含已用于升过的等级。</summary>
    public int Experience { get; private set; }
    public int NextLevelXp => Level == Rules.LevelCap ? 0 : Rules.Next(Level);
    public int Coins { get; private set; }
    public FactionOffice Factions { get; }

    /// <summary>仅供城镇账户结算与失败回滚，拒绝欠款和整数溢出。</summary>
    internal void ChangeCoins(int delta)
    {
        if ((long)Coins + delta is < 0 or > int.MaxValue) throw new InvalidOperationException("铜钱不足或超过上限");
        Coins += delta;
    }
    public StatPoints Spent { get; private set; }
    public int FreePoints => (Level - 1) * Rules.PointsPerLevel - (int)Spent.Total;
    private int SkillBudget => (Level - 1) * Rules.SkillPointsPerLevel;
    private SkillBook _skills;
    public CompanionRoster Companions { get; }
    public int SkillPoints => SkillBudget - _skills.Spent;
    public IReadOnlyDictionary<int, int> SkillRanks => _skills.Ranks;
    public IReadOnlyList<int> Loadout => _skills.Equipped;
    public int StarterSkill => Rules.StarterSkills[Element.ToString()];

    /// <summary>新建或还原合法进度；拒绝非法系别、超支以及跨级的未结算经验。</summary>
    public HeroGrowth(HeroElement element, int level = 1, int experience = 0, int coins = 0, StatPoints spent = default,
        IReadOnlyDictionary<int, int>? ranks = null, IReadOnlyList<int>? loadout = null,
        IReadOnlyList<int>? companions = null, IReadOnlyList<int>? deployed = null, FactionProgress? factions = null)
    {
        Element = element;
        Level = level;
        Experience = experience;
        Coins = coins;
        Spent = spent;
        if (!Enum.IsDefined(element) || level < 1 || level > Rules.LevelCap || coins < 0 ||
            !spent.Includes(default) || spent.Total > (level - 1) * Rules.PointsPerLevel ||
            experience < 0 || experience >= Math.Max(1, NextLevelXp))
            throw new InvalidDataException("角色成长数据不合法");
        Factions = new(factions ?? FactionProgress.New);
        Companions = new(this, companions ?? [], deployed ?? []);
        _skills = new(Element, SkillBudget, KnownElements, ranks, loadout);
    }

    private IEnumerable<HeroElement> KnownElements => Companions.Elements;

    /// <summary>按最新等级创建草稿，不共享可变集合。</summary>
    public SkillBook PlanSkills() => new(Element, SkillBudget, KnownElements, SkillRanks, Loadout);

    /// <summary>确认时按本角色的资格和点数重新验证，不信任外部草稿的预算。</summary>
    public void CommitSkills(SkillBook draft)
    {
        _skills = new(Element, SkillBudget, KnownElements, draft.Ranks, draft.Equipped);
    }

    internal bool CanSpend(StatPoints proposed) => proposed.Includes(Spent) &&
        proposed.Total <= (Level - 1) * Rules.PointsPerLevel;

    internal void Commit(StatPoints proposed) => Spent = proposed;

    /// <summary>胜利时累计奖励，按需跨级，达到等级上限时丢弃溢出经验。</summary>
    internal VictoryReward Win(int enemies)
    {
        if (enemies < 1) throw new ArgumentOutOfRangeException(nameof(enemies));
        var coins = (int)Math.Min(int.MaxValue - Coins, (long)Rules.VictoryCoins * enemies);
        var earned = (long)Rules.VictoryXp * enemies;
        var reward = GainExperience(earned);
        Coins += coins;
        return reward with { Coins = coins };
    }

    /// <summary>仅发放经验，不触发普通讨伐、声望或铜钱奖励。</summary>
    internal VictoryReward GainExperience(long earned)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(earned);
        var remaining = earned + Experience;
        var oldLevel = Level;
        while (Level < Rules.LevelCap && remaining >= NextLevelXp)
        {
            remaining -= NextLevelXp;
            Level++;
        }
        Experience = Level == Rules.LevelCap ? 0 : (int)remaining;
        return new((int)(earned - remaining + Experience), 0, Level - oldLevel);
    }

    internal CharacterStats Stats(StatPoints points)
    {
        int hp = Rules.BaseHp + (Level - 1) * Rules.HpPerLevel + points.Vitality * Rules.HpPerVitality;
        int sp = Rules.BaseSp + (Level - 1) * Rules.SpPerLevel + points.Energy * Rules.SpPerEnergy;
        return new(hp, hp, sp, sp, Rules.BaseAttack + points.Strength, Rules.BaseDefense + points.Defense,
            Rules.BaseIntellect + points.Intellect, Rules.BaseAgility + points.Agility, (int)Element);
    }
}
