using Qhlc.Combat.Effects;
using Qhlc.Core.Public;
using Qhlc.Combat.Rules;
using Qhlc.Inventory.Public;

namespace Qhlc.Combat.Public;

/// <summary>一次战斗的回合引擎。持有独立单位副本，按行动队列结算指令，不依赖 Godot。</summary>
public sealed class Battle
{
    public const int MeleeSkillId = 10000;
    public const int DefaultMeleeP32 = 1;
    private static readonly StrikeEffect Melee = new();

    // 本场战斗独享的单位副本，地图角色只在战后接收最终 HP 和 SP。
    private readonly List<BattleUnit> _units;
    private readonly Dictionary<int, BattleSkill> _skills;
    // 随机指令及其候选池，每回合开始时固定本轮的实际技能。
    private readonly List<(SkillRecord Row, BattleSkill[] Pool)> _randomSkills = new();
    private readonly BattleTargeting _targeting;
    private readonly BattlePlanner _planner;
    private readonly RoundStatusResolver _roundStatuses;
    private readonly Random _selection;
    private readonly int _maxRounds;
    // 仅借用剧情库存，不持有地图角色。HP、SP 在战斗结束时统一回写。
    private readonly PlayerInventory? _bag;
    private readonly List<string> _actionLog = new();
    // 尚未行动的单位 UID，出队后跳过已经阵亡的单位。
    private readonly Queue<int> _remaining = new();
    private int _round;
    private bool _finished;
    private int? _winner;
    private string? _endReason;

    public Battle(IReadOnlyList<BattleUnit> allies, IReadOnlyList<BattleUnit> enemies)
        : this(allies, enemies, Array.Empty<SkillRecord>()) { }

    /// <summary>建立独立回合队列，未绑定剧情背包的对局不开放道具指令。</summary>
    public Battle(IReadOnlyList<BattleUnit> allies, IReadOnlyList<BattleUnit> enemies, IReadOnlyList<SkillRecord> skills,
        SkillCatalog? catalog = null, Random? selection = null, PlayerInventory? bag = null)
    {
        _bag = bag;
        ArgumentOutOfRangeException.ThrowIfGreaterThan(allies.Count, BattleFormation.Capacity, nameof(allies));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(enemies.Count, BattleFormation.Capacity, nameof(enemies));
        _units = allies.Concat(enemies).Select(u => u.CloneForBattle()).ToList();
        foreach (var unit in _units) BattleFormation.Cell(unit.Slot);
        if (_units.DistinctBy(u => u.Uid).Count() != _units.Count)
            throw new ArgumentException("Battle unit identifiers must be unique.");
        catalog ??= SkillCatalog.Default;
        _selection = selection ?? Random.Shared;
        _skills = catalog.ActiveSkills(skills).ToDictionary(s => s.Row.Id);
        foreach (var row in skills.Where(r => catalog.Usage(r) == SkillUse.Random))
        {
            var pool = _skills.Values.Where(s => s.Effect == SkillEffect.Damage && s.Row.Kind is >= 1 and <= 4
                && (row.Kind == 5 || row.Kind == s.Row.Kind)).ToArray();
            if (pool.Length > 0) _randomSkills.Add((row, pool));
        }
        _targeting = new BattleTargeting(_units);
        _planner = new BattlePlanner(_units, _skills);
        _roundStatuses = new RoundStatusResolver(_units);
        _maxRounds = 30;
        StartInteractive();
    }

    public static Battle FromParties(IReadOnlyList<BattleUnit> allies, IReadOnlyList<BattleUnit> enemies) =>
        new(allies, enemies);

    public IReadOnlyList<BattleUnit> Units => _units;
    /// <summary>本回合初始顺序，供界面展示；剩余行动者由队列维护。</summary>
    public IReadOnlyList<int> CurrentOrder { get; private set; } = Array.Empty<int>();
    public int Round => _round;
    public bool IsFinished => _finished;
    // 仅剧情单挑设置，对应本场战斗 UID，不可用于持久化。
    internal int? RivalUid { get; init; }

    /// <summary>主角可对唯一的单挑目标留手；目标剩余生命不高于一半时改为招降。</summary>
    public BattleAction? DuelChoice()
    {
        if (RivalUid is not int uid || CurrentActor is not { Team: 0, Leader: true, CannotAct: false } actor ||
            ByUid(uid) is not { Team: 1, IsAlive: true } rival) return null;
        var kind = rival.Hp <= rival.MaxHp / 2 ? BattleActionKind.Capture : BattleActionKind.Restrain;
        return new(actor.Uid, kind, Targets: [uid]);
    }
    public IReadOnlyDictionary<int, BattleSkill> Skills => _skills;

    private void StartInteractive()
    {
        foreach (var unit in _units)
        {
            unit.Hp = Math.Clamp(unit.Hp, 0, unit.MaxHp);
            unit.Sp = Math.Clamp(unit.Sp, 0, unit.MaxSp);
            unit.Defending = false;
        }
        _round = 0;
        _finished = false;
        _winner = null;
        _endReason = null;
        _actionLog.Clear();
        CheckEnd(false);
    }

    /// <summary>确定随机技能和先手顺序。上一轮的指令未消费完时禁止再次开轮。</summary>
    public IReadOnlyList<int> BeginInteractiveRound()
    {
        if (_finished) return Array.Empty<int>();
        if (_remaining.Count != 0) throw new InvalidOperationException("Round already in progress.");
        _round++;
        // Freeze random choices for the whole round. Preview and rendering never roll a second time.
        foreach (var (row, pool) in _randomSkills)
        {
            var chosen = pool[_selection.Next(pool.Length)];
            _skills[row.Id] = new(row with { P32 = chosen.Row.P32, Kind = chosen.Row.Kind }, chosen.Effects,
                chosen.TargetCount, chosen.Row.Id);
        }
        foreach (var unit in _units) unit.Defending = false;
        CurrentOrder = _units.Where(u => u.IsAlive)
            .OrderByDescending(u => u.Initiative).ThenBy(u => u.Team).ThenBy(u => u.Slot).Select(u => u.Uid).ToList();
        foreach (var uid in CurrentOrder) _remaining.Enqueue(uid);
        return CurrentOrder;
    }

    public BattleUnit? CurrentActor => !_finished && _remaining.TryPeek(out var uid) ? ByUid(uid) : null;

    public BattleAction PlanFor(BattleUnit actor) => _planner.PlanFor(actor);

    /// <summary>返回可作为首选目标的单位，具体波及范围由预览和执行阶段展开。</summary>
    public IReadOnlyList<BattleUnit> TargetCandidates(BattleUnit actor, BattleSkill? skill) =>
        _targeting.Candidates(actor, skill);

    /// <summary>当前行动者能否打开行囊。只对存活、可行动的己方主角开放。</summary>
    public bool CanOpenBag => _bag != null && CurrentActor is { Team: 0, Leader: true, CannotAct: false, IsAlive: true };

    /// <summary>只读快照，反复打开或取消均不扣库存和回合。</summary>
    public IReadOnlyList<BattleMedicine> Medicines()
    {
        if (!CanOpenBag || CurrentActor is not { } actor || _bag == null) return [];
        return Medicine.All.Select(item => new BattleMedicine(item.Id, item.Name, _bag.CountOf(item.Id),
            item.Preview(_bag, actor.Hp, actor.MaxHp, actor.Sp, actor.MaxSp))).Where(m => m.Count > 0).ToArray();
    }

    /// <summary>消费当前单位的指令。无效用药或招降保留行动权；最后一个行动者完成后处理回合末。</summary>
    public BattleStep ExecuteAction(BattleAction action, Random rng)
    {
        if (CurrentActor is not { } actor || actor.Uid != action.Actor)
            throw new InvalidOperationException("No matching active turn.");
        if (action.Kind == BattleActionKind.Medicine && !actor.CannotAct &&
            (action.Targets != null || action.SkillId != null ||
             !Medicines().Any(m => m.Id == action.ItemId && m.Preview != default)))
            return new BattleStep(action, "当前无法使用此药品。", []);
        if (action.Kind is BattleActionKind.Restrain or BattleActionKind.Capture && !actor.CannotAct &&
            (DuelChoice() is not { } choice || choice.Kind != action.Kind || action.Targets is not [var uid] ||
             uid != RivalUid || action.SkillId != null || action.ItemId != null))
            return new BattleStep(action, "当前不能对该目标使用单挑指令。", []);
        _remaining.Dequeue();
        var step = Resolve(actor, action, rng);
        while (_remaining.TryPeek(out var next) && !ByUid(next)!.IsAlive) _remaining.Dequeue();
        if (_remaining.Count == 0 && !_finished)
        {
            var endHits = _roundStatuses.Resolve(rng);
            if (endHits.Count > 0)
            {
                var endText = string.Join("、", endHits.Select(hit =>
                    $"{ByUid(hit.Target)?.Name ?? "目標"} {hit.Text}"));
                step = step with
                {
                    Message = $"{step.Message} 回合結束：{endText}。",
                    RoundEndHits = endHits,
                };
                _actionLog[^1] = step.Message;
            }
            CheckEnd(true);
        }
        return step;
    }

    /// <summary>按行动能力和指令类型分派结算，并产生本步日志。</summary>
    private BattleStep Resolve(BattleUnit actor, BattleAction action, Random rng)
    {
        if (actor.CannotAct)
        {
            var status = BattleStatus.Name(actor.Statuses.Keys.First(BattleStatus.BlocksAction));
            return Record(action, $"{actor.Name} {status}，無法行動。", Array.Empty<BattleHit>());
        }
        if (action.Kind == BattleActionKind.Capture)
        {
            Finish("recruited", 0);
            return Record(action, $"{ByUid(RivalUid!.Value)!.Name} 心服，愿同行。", []);
        }
        if (action.Kind == BattleActionKind.Restrain)
        {
            // 单挑专用的非致命试探，每击削去四分之一最大生命，向上取整。
            var rival = ByUid(RivalUid!.Value)!;
            var amount = Math.Min(rival.Hp - 1, (rival.MaxHp + 3) / 4);
            rival.Hp -= amount;
            return Record(action, $"{actor.Name} 留手，{rival.Name} 生命 -{amount}。", [new(rival.Uid, amount)]);
        }
        if (action.Kind == BattleActionKind.Medicine)
        {
            var item = Medicine.All.Single(m => m.Id == action.ItemId);
            var delta = Medicine.Consume(_bag!, item.Id, actor.Hp, actor.MaxHp, actor.Sp, actor.MaxSp);
            actor.Hp += delta.Hp;
            actor.Sp += delta.Sp;
            var hit = new BattleHit(actor.Uid, -delta.Hp, Kind: delta.Hp > 0 ? HitKind.Heal : HitKind.Sp, SpDelta: delta.Sp);
            return Record(action, $"{actor.Name} 服用{item.Name}，{hit.Text}。", [hit]);
        }
        if (action.Kind == BattleActionKind.Defend)
        {
            actor.Defending = true;
            return Record(action, $"{actor.Name} 進入防禦姿態。", Array.Empty<BattleHit>());
        }
        if (action.Kind == BattleActionKind.Flee)
        {
            var escaped = rng.NextDouble() < 0.5;
            if (escaped) Finish("fled", null);
            return Record(action, escaped ? $"{actor.Name} 成功脫離戰鬥。" : $"{actor.Name} 逃跑失敗。", Array.Empty<BattleHit>());
        }

        if (action.Kind == BattleActionKind.Skill)
        {
            if (action.SkillId is not { } id || !actor.Skills.Contains(id) || !_skills.TryGetValue(id, out var skill))
                return Record(action, $"{actor.Name} 無法使用此特技。", []);
            return UseSkill(actor, action, skill.For(actor), rng);
        }

        var target = _targeting.MeleeTarget(actor, action);
        if (target is null)
            return Record(action, "沒有可攻擊的目標。", Array.Empty<BattleHit>());

        var hits = new List<BattleHit>();
        var melee = new SkillRecord(MeleeSkillId, "肉搏", 0, 0, DefaultMeleeP32, 1);
        Melee.Apply(new(actor, target, melee, _units, rng, hits));
        CheckEnd(false);
        return Record(action, $"{actor.Name} 攻擊 {target.Name}，{Describe(hits)}。", hits);
    }

    /// <summary>只读预览命中对象，供特效定位；不会扣 SP、修改状态或抽取伤害。</summary>
    public IReadOnlyList<BattleUnit> PreviewSkillTargets(BattleAction action)
    {
        if (CurrentActor is not { } actor || actor.Uid != action.Actor || actor.CannotAct
            || action.Kind != BattleActionKind.Skill || action.SkillId is not { } id
            || !actor.Skills.Contains(id) || !_skills.TryGetValue(id, out var skill) || actor.Sp < actor.SpCost(skill))
            return [];
        return _targeting.SkillTargets(actor, action, skill.For(actor));
    }

    /// <summary>每次施法只扣一次 SP；逐目标应用效果，被拦截时终止该目标后续效果。</summary>
    private BattleStep UseSkill(BattleUnit actor, BattleAction action, BattleSkill skill, Random rng)
    {
        var row = skill.Row;
        var cost = actor.SpCost(skill);
        if (actor.Sp < cost)
            return Record(action, $"{actor.Name} SP 不足，無法使用 {row.Name}。", Array.Empty<BattleHit>());
        var targets = _targeting.SkillTargets(actor, action, skill);
        if (targets.Count == 0)
            return Record(action, "沒有符合技能效果的目標。", Array.Empty<BattleHit>());

        actor.Sp -= cost;
        var hits = new List<BattleHit>();
        foreach (var target in targets)
        {
            var context = new EffectContext(actor, target, row, _units, rng, hits) { Profile = skill.Profile };
            foreach (var effect in skill.Effects)
            {
                if (!actor.IsAlive) break;
                if (!effect.CanTarget(actor, target)) continue;
                effect.Apply(context);
                if (context.Intercepted) break;
            }
        }
        CheckEnd(false);
        return Record(action, $"{actor.Name} 使用 {row.Name}，{Describe(hits)}。", hits);
    }

    private static string Describe(IEnumerable<BattleHit> hits) => string.Join("、", hits.Select(h => h.Text));

    public BattleOutcome CreateOutcome() => new(_winner, _round, _endReason, _actionLog.ToArray(), _units.ToArray());

    /// <summary>跳过场景与动画，使用同一决策和结算入口推演到战斗结束。</summary>
    public BattleOutcome RunAuto(Random rng)
    {
        while (!_finished)
        {
            if (CurrentActor is null) BeginInteractiveRound();
            while (CurrentActor is { } actor) ExecuteAction(PlanFor(actor), rng);
        }
        return CreateOutcome();
    }

    private BattleStep Record(BattleAction action, string message, IReadOnlyList<BattleHit> hits)
    {
        var log = $"R{_round} {message}";
        _actionLog.Add(log);
        return new BattleStep(action, log, hits);
    }

    private BattleUnit? ByUid(int uid) => _units.FirstOrDefault(u => u.Uid == uid);
    private List<BattleUnit> AliveOf(int team) => _units.Where(u => u.Team == team && u.IsAlive).ToList();

    /// <summary>依次检查队长阵亡、全队阵亡和回合上限。仅在回合末检查上限。</summary>
    private void CheckEnd(bool afterTick)
    {
        foreach (var team in new[] { 0, 1 })
        {
            var leader = _units.FirstOrDefault(u => u.Team == team && u.Leader);
            if (leader is not null && !leader.IsAlive)
            {
                Finish($"leader-died:{team}", team == 0 ? 1 : 0);
                return;
            }
        }
        foreach (var team in new[] { 0, 1 })
        {
            if (AliveOf(team).Count == 0)
            {
                Finish($"wipe:{team}", team == 0 ? 1 : 0);
                return;
            }
        }
        if (afterTick && _round >= _maxRounds) Finish("round-limit", null);
    }

    private void Finish(string reason, int? winner)
    {
        _finished = true;
        _endReason = reason;
        _winner = winner;
    }
}
