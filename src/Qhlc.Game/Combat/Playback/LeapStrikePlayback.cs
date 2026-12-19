using Godot;

namespace Qhlc.Game;

/// <summary>跃至目标前方挥击并跳回阵位。子类安排命中图层和回跳时刻。</summary>
internal abstract class LeapStrikePlayback(SkillContext cast) : SkillPlayback(cast)
{
    private Vector2 _contact;
    private double _returnAt, _returnDuration;
    private bool _struck, _returning;

    protected sealed override double Schedule()
    {
        // 选点 1（0x6c7668）：距目标 60 战场像素，往返速度均为 720 像素/秒。
        _contact = Cast.Primary - (Cast.Forward * 60).Round() * Cast.Scale;
        double Travel(Vector2 point) => Math.Max(0.001, point.DistanceTo(_contact) / Cast.Scale / 720);
        var hit = Travel(Cast.Caster);
        _returnAt = ScheduleStrike(hit);
        _returnDuration = Travel(Cast.Home);
        // 回跳起至少保留 500 毫秒恢复期；目标的落地动作可以更晚结束。
        FinishAt = Math.Max(FinishAt, _returnAt + Math.Max(0.5, _returnDuration));
        return hit;
    }

    /// <summary>按抵达时刻安排攻击，返回施法者开始回跳的时刻（秒）。</summary>
    protected abstract double ScheduleStrike(double hit);

    protected override void Update()
    {
        if (Cast.Actor is not { } actor) return;
        var back = Elapsed >= _returnAt;
        if (back && !_returning)
        {
            _returning = true;
            actor.PlayAction(BattlePose.Airborne, _returnAt + _returnDuration - Elapsed);
        }
        else if (!back && !_struck && Elapsed >= HitAt)
        {
            _struck = true;
            actor.RestartStrike(false, _returnAt - Elapsed);
        }
        var t = (float)Math.Clamp(back ? (Elapsed - _returnAt) / _returnDuration : Elapsed / HitAt, 0, 1);
        actor.Position = (back ? _contact.Lerp(Cast.Home, t) : Cast.Caster.Lerp(_contact, t))
            + Vector2.Up * BattleFxPlayer.ArcHeight(t) * Cast.Scale;
    }

    internal override void Cleanup()
    {
        if (Cast.Actor is { } actor && GodotObject.IsInstanceValid(actor)) actor.Position = Cast.Home;
        base.Cleanup();
    }
}
