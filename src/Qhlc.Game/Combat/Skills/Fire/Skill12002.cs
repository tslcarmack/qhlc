using Godot;

namespace Qhlc.Game;

/// <summary>烈火（12002）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 冲至目标身前 60 像素施法，起火后切换为爆炎，同时发声并跳回原位。
/// 原表现类：TRagFire。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill12002(SkillContext cast) : SkillPlayback(cast)
{
    private Vector2 _near;
    private double _arrive, _back;
    private bool _casting, _returning;

    protected override double Schedule()
    {
        _near = Cast.Primary - (Cast.Forward * 60).Round() * Cast.Scale;
        _arrive = Cast.Home.DistanceTo(_near) / (1000 * Cast.Scale);
        var ignition = Cast.Strip(10037) with { X = 5 };
        // TRagFire replaces slot 6 on the falling edge of the actor's cast flag.
        var pose = Cast.Actor?.PoseDuration(BattlePose.Cast) ?? 0;
        var duration = pose > Cast.StrikeSeconds ? pose - Cast.StrikeSeconds : ignition.Frames * ignition.Interval / 1000.0;
        var start = _arrive + Cast.StrikeSeconds;
        Emit(ignition, Cast.Primary, start, duration);
        var hit = start + duration;
        Emit(Cast.Strip(10055) with { X = 5 }, Cast.Primary, hit);
        _back = Math.Max(0.001, _arrive);
        FinishAt = hit + _back;
        return hit;
    }

    protected override void Update()
    {
        if (Cast.Actor is not { } actor) return;
        if (Elapsed < _arrive)
        {
            actor.Position = Cast.Home.Lerp(_near, (float)(Elapsed / _arrive));
            return;
        }
        if (Elapsed < HitAt)
        {
            actor.Position = _near;
            if (!_casting) actor.PlayAction(BattlePose.Cast, HitAt - Elapsed);
            _casting = true;
            return;
        }
        if (!_returning) actor.PlayAction(BattlePose.Airborne, FinishAt - Elapsed);
        _returning = true;
        var t = (float)Math.Clamp((Elapsed - HitAt) / _back, 0, 1);
        actor.Position = _near.Lerp(Cast.Home, t) + Vector2.Up * BattleFxPlayer.ArcHeight(t) * Cast.Scale;
    }

    internal override void Cleanup()
    {
        if (Cast.Actor is { } actor && GodotObject.IsInstanceValid(actor)) actor.Position = Cast.Home;
        base.Cleanup();
    }
}
