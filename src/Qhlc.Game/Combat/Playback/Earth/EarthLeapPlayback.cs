using Godot;

namespace Qhlc.Game;

// Both attacks jump to selector 1 at distance 60 (0x6c7668), strike on
// arrival, then start a 500ms recovery timer when the return jump begins.
/// <summary>地系跳斩的出击与归位流程，命中图层由子类提供。</summary>
internal abstract class EarthLeapPlayback(SkillContext cast) : SkillPlayback(cast)
{
    private Vector2 _contact;
    private double _returnAt, _returnDuration;
    private bool _struck, _returning;

    protected sealed override double Schedule()
    {
        _contact = Cast.Primary - (Cast.Forward * 60).Round() * Cast.Scale;
        double Travel(Vector2 point) => Math.Max(0.001, point.DistanceTo(_contact) / Cast.Scale / 720);
        var hit = Travel(Cast.Caster);
        _returnAt = ScheduleStrike(hit);
        _returnDuration = Travel(Cast.Home);
        FinishAt = _returnAt + Math.Max(0.5, _returnDuration);
        return hit;
    }

    protected abstract double ScheduleStrike(double hit);

    protected sealed override void Update()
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
