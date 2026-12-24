using Qhlc.Combat.Skills;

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

    /// <summary>按技能表编号保存入战阶数，未记录阶数的单位使用一阶。</summary>
    internal IReadOnlyDictionary<int, int>? SkillRanks { get; init; }

    /// <summary>预览、自动指令与实际扣费统一使用 Skill.Dat +24，不按技能等级虚构折扣。</summary>
    public int SpCost(BattleSkill skill) => skill.Row.Mp;

    public bool Defending { get; set; }
    public int FrozenTurns => Statuses.GetValueOrDefault(BattleStatus.Frozen);
    public bool CannotAct => Statuses.Keys.Any(BattleStatus.BlocksAction);
    /// <summary>状态编号到剩余回合数的映射，回合末统一递减。</summary>
    public Dictionary<int, int> Statuses { get; } = new();
    // 回合和触发次数独立。只给有等级参数的状态保存快照，移除时同时清理。
    private readonly Dictionary<int, SkillLevelProfile> _profiles = new();
    private readonly Dictionary<int, int> _charges = new();

    /// <summary>有次数限制的状态剩余触发数。无次数限制或已解除时返回空。</summary>
    public int? RemainingCharges(int status) => _charges.TryGetValue(status, out var left) ? left : null;

    internal SkillLevelProfile StatusProfile(int status) => _profiles.GetValueOrDefault(status, SkillLevelProfile.Base);

    /// <summary>只有实际拦截后才扣次；最后一次仍生效，随即解除。</summary>
    internal void ConsumeCharge(int status)
    {
        if (!_charges.TryGetValue(status, out var count)) return;
        if (count <= 1) RemoveStatus(status);
        else _charges[status] = count - 1;
    }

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

    internal void ApplyStatus(int id, int skillId, int turns, SkillLevelProfile profile)
    {
        Statuses[id] = turns;
        _profiles[id] = profile;
        if (profile.Charges is int charges) _charges[id] = charges;
        else _charges.Remove(id);
        if (id == BattleStatus.Guard) GuardSource = skillId;
    }

    internal void RemoveStatus(int id)
    {
        Statuses.Remove(id);
        _profiles.Remove(id);
        _charges.Remove(id);
        if (id == BattleStatus.Guard) GuardSource = null;
        if (id == BattleStatus.Protect) Protector = null;
    }

    internal void ClearStatuses()
    {
        Statuses.Clear();
        _profiles.Clear();
        _charges.Clear();
        GuardSource = null;
        Protector = null;
    }

    public bool IsAlive => Hp > 0;

    /// <summary>创建独立单位；演练和测试可按技能编号提供阶数，进入战斗时复制。</summary>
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
        IReadOnlyList<int>? skills = null,
        IReadOnlyDictionary<int, int>? skillRanks = null)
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
            SkillRanks = skillRanks,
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
            SkillRanks = SkillRanks == null ? null : new Dictionary<int, int>(SkillRanks),
            Passives = BattlePassive.Resolve(Skills),
            GuardSource = GuardSource,
            Protector = Protector,
            Defending = false,
        };
        foreach (var (status, turns) in Statuses)
            clone.Statuses[status] = turns;
        foreach (var (status, profile) in _profiles) clone._profiles[status] = profile;
        foreach (var (status, left) in _charges) clone._charges[status] = left;
        return clone;
    }
}
