using Godot;

namespace Qhlc.Game;

/// <summary>单个受击节拍。位移以原站位为基准，离地、落地和复位不改变逻辑阵位。</summary>
internal sealed class ImpactMotion(BattleActorView target, double start, double seconds, Vector2 push, float lift, bool fall)
{
    internal BattleActorView Target => target;
    private bool _started, _finished;

    /// <summary>时间由技能播放器提供，单位为秒；每击只重启一次受伤动作。</summary>
    internal void Sample(double elapsed)
    {
        if (_finished || elapsed < start) return;
        var t = (float)((elapsed - start) / seconds);
        if (t >= 1 || !target.Alive)
        {
            Clear();
            return;
        }
        if (!_started)
        {
            _started = true;
            target.PlayAction(BattlePose.Hurt, Math.Min(0.32, seconds * 0.7));
        }
        var flight = Mathf.Min(1, t / 0.55f);
        var position = push * (flight * (2 - flight)) + Vector2.Up * (4 * lift * flight * (1 - flight));
        target.SkillMotion.Position = position.Lerp(Vector2.Zero, Mathf.SmoothStep(0.7f, 1, t));
        if (fall && t >= 0.32f)
            target.Knockdown = t < 0.8f ? (push.X > 0, (t - 0.32) * seconds) : null;
    }

    internal void Clear()
    {
        if (_started && !_finished && GodotObject.IsInstanceValid(target.SkillMotion))
        {
            target.SkillMotion.Position = Vector2.Zero;
            if (fall) target.Knockdown = null;
        }
        _finished = true;
    }
}
