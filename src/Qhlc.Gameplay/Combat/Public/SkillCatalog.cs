using Qhlc.Combat.Effects;
using System.Text.Json;
using Qhlc.Core.Public;
using static Qhlc.Combat.Public.BattleStatus;

namespace Qhlc.Combat.Public;

/// <summary>技能的使用方式，决定它能否进入主动菜单、随机池或被动结算。</summary>
public enum SkillUse { Active, Passive, Triggered, Utility, Command, Random, Unknown }

/// <summary>合并技能表与嵌入的 skill_rules.json，将效果名称绑定到共享的规则对象。</summary>
public sealed class SkillCatalog
{
    private sealed record Rule(int[] Ids, string[] Effects, int? Targets, double? StatusChance);
    private sealed record Rules(Rule[] Active, int[] Passive, int[] Triggered, int[] Utility, int[] Command, int[] Random);
    private readonly Dictionary<int, SkillUse> _uses = new();
    private readonly Dictionary<int, (ISkillEffect[] Effects, int? Count)> _active = new();
    private static readonly ISkillEffect[] Attack = [new StrikeEffect()];
    public static SkillCatalog Default { get; } = LoadDefault();

    private static SkillCatalog LoadDefault()
    {
        using var stream = typeof(SkillCatalog).Assembly.GetManifestResourceStream("Qhlc.Combat.skill_rules.json")
            ?? throw new InvalidDataException("Missing skill rules");
        return new SkillCatalog(stream);
    }

    public SkillCatalog(Stream json, IReadOnlyDictionary<string, ISkillEffect>? extensions = null)
    {
        var effects = BuiltIns();
        if (extensions != null)
            foreach (var (name, effect) in extensions) effects.Add(name, effect);
        var rules = JsonSerializer.Deserialize<Rules>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidDataException("Invalid skill rules");
        foreach (var rule in rules.Active)
        {
            if (rule.Effects.Length == 0 || rule.Targets is < 1 or > BattleFormation.Capacity)
                throw new InvalidDataException("Invalid skill effects or target count");
            var sequence = rule.Effects.Select(name => effects.TryGetValue(name, out var effect) ? effect
                : throw new InvalidDataException($"Unknown skill effect '{name}'")).ToArray();
            // 概率只作用于状态，不影响前置伤害，也不修改其他技能共享的必定生效实例。
            if (rule.StatusChance is double chance)
            {
                if (chance is < 0 or > 1 || !sequence.Any(effect => effect is ApplyStatusEffect))
                    throw new InvalidDataException("Invalid status chance or missing status effect");
                for (var i = 0; i < sequence.Length; i++)
                    if (sequence[i] is ApplyStatusEffect status) sequence[i] = status.WithChance(chance);
            }
            Register(rule.Ids, SkillUse.Active);
            foreach (var id in rule.Ids) _active.Add(id, (sequence, rule.Targets));
        }
        Register(rules.Passive, SkillUse.Passive);
        Register(rules.Triggered, SkillUse.Triggered);
        Register(rules.Utility, SkillUse.Utility);
        Register(rules.Command, SkillUse.Command);
        Register(rules.Random, SkillUse.Random);
    }

    private void Register(IEnumerable<int> ids, SkillUse use)
    {
        foreach (var id in ids)
            if (!_uses.TryAdd(id, use)) throw new InvalidDataException($"Duplicate skill rule {id}");
    }

    /// <summary>优先查显式分类，未登记记录再根据技能家族判断是否可用。</summary>
    public SkillUse Usage(SkillRecord row) => _uses.GetValueOrDefault(row.Id,
        row.Kind is 1 or 2 or 3 or 4 or 16 or 18 or 19 ? SkillUse.Active : SkillUse.Unknown);

    /// <summary>将主动技能记录绑定到效果列表；未配置的可用技能采用默认攻击。</summary>
    public IEnumerable<BattleSkill> ActiveSkills(IEnumerable<SkillRecord> rows)
    {
        foreach (var row in rows)
        {
            if (_active.TryGetValue(row.Id, out var rule)) yield return new(row, rule.Effects, rule.Count);
            else if (Usage(row) == SkillUse.Active) yield return new(row, Attack);
        }
    }

    /// <summary>定义配置文件中效果名称与规则实现之间的映射。</summary>
    private static Dictionary<string, ISkillEffect> BuiltIns() => new()
    {
        ["damage"] = Attack[0],
        ["drain"] = new StrikeEffect(true),
        ["burnSp"] = new EnemyEffect(SkillEffect.BurnSp, c => c.ChangeSp(c.Target, -c.Power())),
        ["inspect"] = new EnemyEffect(SkillEffect.Inspect, c => c.Hits.Add(new(c.Target.Uid, 0,
            Status: $"HP {c.Target.Hp}/{c.Target.MaxHp} 屬性 {c.Target.Element}", Kind: HitKind.Inspect))),
        ["heal"] = new RestoreEffect(SkillEffect.Heal),
        ["restoreSp"] = new RestoreEffect(SkillEffect.RestoreSp),
        ["revive"] = new RestoreEffect(SkillEffect.Revive),
        ["roots"] = new ApplyStatusEffect(Roots),
        ["freeze"] = new ApplyStatusEffect(Frozen),
        ["whirlwind"] = new ApplyStatusEffect(Whirlwind),
        ["stun"] = new ApplyStatusEffect(Stun),
        ["sleep"] = new ApplyStatusEffect(Sleep),
        ["bind"] = new ApplyStatusEffect(Bind),
        ["confuse"] = new ApplyStatusEffect(Confusion),
        ["poison"] = new ApplyStatusEffect(Poison),
        ["guard"] = new ApplyStatusEffect(Guard),
        ["focus"] = new ApplyStatusEffect(Focus),
        ["weaken"] = new ApplyStatusEffect(Weaken),
        ["empower"] = new ApplyStatusEffect(Empower),
        ["slow"] = new ApplyStatusEffect(Slow),
        ["haste"] = new ApplyStatusEffect(Haste),
        ["dodge"] = new ApplyStatusEffect(Dodge),
        ["hide"] = new ApplyStatusEffect(Hidden),
        ["clone"] = new ApplyStatusEffect(Clone),
        ["protect"] = new ApplyStatusEffect(Protect),
        ["mirror"] = new ApplyStatusEffect(Mirror),
        ["reflectStatus"] = new ApplyStatusEffect(ReflectStatus),
        ["dispelGuard"] = new RemoveStatusEffect(Guard),
        ["dispelMirror"] = new RemoveStatusEffect(Mirror, ReflectStatus),
        ["dispelProtect"] = new RemoveStatusEffect(Protect),
        ["cleanse"] = new RemoveStatusEffect(),
        ["thaw"] = new RemoveStatusEffect(Frozen),
        ["antidote"] = new RemoveStatusEffect(Poison),
        ["wake"] = new RemoveStatusEffect(Sleep),
        ["clarify"] = new RemoveStatusEffect(Confusion),
    };
}
