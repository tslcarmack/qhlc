using Qhlc.Player.Public;

namespace Qhlc.Combat.Public;

/// <summary>战斗单位（可变 HP/SP，供回合引擎就地结算）。</summary>
public sealed class BattleUnit
{
    /// <summary>本场唯一编号，连接指令、结算记录和显示节点。</summary>
    public int Uid { get; init; }
    public string Name { get; init; } = "";
    /// <summary>0 = 我方，1 = 敌方。</summary>
    public int Team { get; init; }
    /// <summary>本方从零开始的阵位，交由 BattleFormation 换算为行列。</summary>
    public int Slot { get; init; }
    public int MaxHp { get; set; }
    public int Hp { get; set; }
    public int MaxSp { get; set; }
    public int Sp { get; set; }
    public int Atk { get; init; }
    public int Def { get; init; }
    public int Intel { get; init; }
    public int Agi { get; init; }
    public int Element { get; init; }
    public bool Leader { get; init; }
    public IReadOnlyList<int> Skills { get; init; } = Array.Empty<int>();
    internal IReadOnlyDictionary<int, int>? SkillRanks { get; init; }

    /// <summary>按开战时的个人阶数计算实耗。未挂剧情成长的单位保留原表消耗。</summary>
    public int SpCost(BattleSkill skill) => SkillRanks == null ? skill.Row.Mp :
        SkillTree.Default.SpCost(skill.Row.Mp, SkillRanks.GetValueOrDefault(skill.Row.Id));

    public bool Defending { get; set; }
    public int FrozenTurns => Statuses.GetValueOrDefault(BattleStatus.Frozen);
    public bool CannotAct => Statuses.Keys.Any(BattleStatus.BlocksAction);
    /// <summary>状态编号到剩余回合数的映射，回合末统一递减。</summary>
    public Dictionary<int, int> Statuses { get; } = new();
    public bool HasIceWall => GuardSource == BattleStatus.IceWallSkill && Statuses.ContainsKey(BattleStatus.Guard);
    public bool HasBoundary => GuardSource == BattleStatus.BoundarySkill && Statuses.ContainsKey(BattleStatus.Guard);
    /// <summary>只有金钟罩来源的有效护盾会格挡直接攻击，同时驱动人物身上的金钟图层。</summary>
    public bool HasGoldShield => GuardSource == BattleStatus.GoldShieldSkill && Statuses.ContainsKey(BattleStatus.Guard);
    /// <summary>护盾的来源技能，决定护盾的规则、名称和美术。新护盾会替换旧来源。</summary>
    private int? GuardSource { get; set; }
    /// <summary>护主者的战斗 UID；护主状态失效时同步清除。</summary>
    internal int? Protector { get; set; }
    internal bool AutoRevived { get; set; }
    internal BattlePassive[] Passives { get; private init; } = [];
    public int Initiative => Statuses.ContainsKey(BattleStatus.Slow) ? 1
        : Statuses.ContainsKey(BattleStatus.Haste) ? Agi * 2 : Agi;

    public string StatusName(int id) => id switch
    {
        BattleStatus.Guard when HasIceWall => "冰牆",
        BattleStatus.Guard when HasBoundary => "結界",
        BattleStatus.Guard when HasGoldShield => "金鐘罩",
        _ => BattleStatus.Name(id),
    };

    internal void ApplyStatus(int id, int skillId, int turns)
    {
        Statuses[id] = turns;
        if (id == BattleStatus.Guard) GuardSource = skillId;
    }

    internal void RemoveStatus(int id)
    {
        Statuses.Remove(id);
        if (id == BattleStatus.Guard) GuardSource = null;
        if (id == BattleStatus.Protect) Protector = null;
    }

    internal void ClearStatuses()
    {
        Statuses.Clear();
        GuardSource = null;
        Protector = null;
    }

    public bool IsAlive => Hp > 0;

    public static BattleUnit Create(
        int uid,
        string name,
        int team = 0,
        int slot = 0,
        int hp = 100,
        int atk = 20,
        int def = 10,
        int intel = 10,
        int agi = 10,
        int maxSp = 50,
        int sp = -1,
        bool leader = false,
        int element = 0,
        IReadOnlyList<int>? skills = null)
    {
        var resolvedSp = sp < 0 ? maxSp : sp;
        return new BattleUnit
        {
            Uid = uid,
            Name = name,
            Team = team,
            Slot = slot,
            MaxHp = hp,
            Hp = hp,
            MaxSp = maxSp,
            Sp = resolvedSp,
            Atk = atk,
            Def = def,
            Intel = intel,
            Agi = agi,
            Element = element,
            Leader = leader,
            Skills = skills ?? Array.Empty<int>(),
        };
    }

    /// <summary>为新战斗隔离可变数值和状态，避免污染传入的单位。</summary>
    internal BattleUnit CloneForBattle()
    {
        var clone = new BattleUnit
        {
            Uid = Uid,
            Name = Name,
            Team = Team,
            Slot = Slot,
            MaxHp = MaxHp,
            Hp = Hp,
            MaxSp = MaxSp,
            Sp = Sp,
            Atk = Atk,
            Def = Def,
            Intel = Intel,
            Agi = Agi,
            Element = Element,
            Leader = Leader,
            Skills = Skills,
            SkillRanks = SkillRanks,
            Passives = BattlePassive.Resolve(Skills),
            GuardSource = GuardSource,
            Protector = Protector,
            Defending = false,
        };
        foreach (var (status, turns) in Statuses)
            clone.Statuses[status] = turns;
        return clone;
    }
}
