using Godot;
using Qhlc.Combat.Public;
using static Qhlc.Game.FxCatalog;

namespace Qhlc.Game;

/// <summary>一次施法的时间轴，单位为秒。子类安排图层和声音，基类保证命中事件只触发一次。</summary>
internal abstract class SkillPlayback(SkillContext context)
{
    protected SkillContext Cast { get; } = context;
    protected double Elapsed { get; private set; }
    /// <summary>从施法起点算起的结算时刻，单位为秒。</summary>
    protected internal double HitAt { get; private set; }
    /// <summary>允许结束动作的最早时刻，仍须等战场上的临时图层播完。</summary>
    protected double FinishAt { get; set; }
    internal double? ReleaseSound { get; private protected set; }
    internal double? FollowSound { get; private protected set; }
    internal bool PlayImpactSound { get; private protected set; } = true;
    internal List<double> RepeatedSounds { get; } = [];
    internal List<double> ImpactSounds { get; } = [];
    internal List<double> FollowSounds { get; } = [];
    // 选择器的第 3 至 8 个声音槽可能不在生成表中，按已核实的调用单独排程。
    internal List<BattleAudio.Cue> ExtraSounds { get; } = [];

    protected void Sound(double at, string file)
    {
        ExtraSounds.Add(new(at, file));
        FinishAt = Math.Max(FinishAt, at);
    }
    internal double? SecondSound { get; private protected set; }
    internal double? ThirdSound { get; private protected set; }
    /// <summary>到达命中时间后通知控制器执行本次指令。</summary>
    internal event Action? Impact;
    private bool _hit;
    private HashSet<BattleActorView>? _damaged;
    private readonly List<ImpactMotion> _motions = [];

    /// <summary>安排一次身体反应，不另发伤害事件。位移与抬升均用战场像素。</summary>
    protected void React(double at, double seconds, Vector2 displacement, float height, bool fall = false, int? index = null)
    {
        FinishAt = Math.Max(FinishAt, at + seconds);
        for (var i = 0; i < Cast.Views.Count; i++)
        {
            if (index != null && index != i) continue;
            _motions.Add(new ImpactMotion(Cast.Views[i], at, seconds, displacement * Cast.Scale, height * Cast.Scale, fall));
        }
    }

    /// <summary>收窄到实际受伤者；闪避、护主、镜反弹不应使原目标被炸飞。独立回放无规则结算。</summary>
    internal void ResolveHits(IReadOnlyList<BattleHit> hits, IReadOnlyDictionary<int, BattleActorView> actors)
    {
        _damaged = [];
        foreach (var hit in hits)
            if (hit.Kind == HitKind.Damage && hit.Amount > 0 && actors.TryGetValue(hit.Target, out var view))
                _damaged.Add(view);
    }

    protected bool WasHit(BattleActorView target) => _damaged == null || _damaged.Contains(target);

    internal double Start() => HitAt = Schedule();
    /// <summary>安排图层和声音，返回相对施法起点的命中秒数。</summary>
    protected abstract double Schedule();
    protected virtual void Update() { }
    /// <summary>推进本次施法时间。大步长跨过命中点时也只触发一次回调。</summary>
    internal bool Advance(double delta)
    {
        Elapsed += delta;
        if (!_hit && Elapsed >= HitAt)
        {
            _hit = true;
            Impact?.Invoke();
        }
        Update();
        foreach (var motion in _motions)
            if (WasHit(motion.Target)) motion.Sample(Elapsed);
        return _hit && Elapsed >= FinishAt;
    }

    protected double Emit(Spawn strip, Vector2 at, double start, double hold = 0, double fade = 0) =>
        Cast.Player.AddParticle(strip, at, start, hold: hold, fadeIn: fade, scale: Cast.Scale);

    /// <summary>按图条速度换算飞行时长，返回预计到达时刻。</summary>
    protected double Fly(Spawn strip, Vector2 from, Vector2 to, double start)
    {
        var travel = Cast.Player.FlightTime(from, to, strip.PixelsPerMs);
        Cast.Player.AddParticle(strip, to, start, from, travel, scale: Cast.Scale);
        return start + travel;
    }

    /// <summary>解除命中回调，清除目标的临时位移和缩放。</summary>
    internal virtual void Cleanup()
    {
        Impact = null;
        foreach (var motion in _motions) motion.Clear();
        foreach (var view in Cast.Views)
            if (GodotObject.IsInstanceValid(view.SkillMotion)) view.SkillMotion.Transform = Transform2D.Identity;
    }
}
