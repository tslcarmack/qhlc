using Godot;

namespace Qhlc.Game;

// TThrough and TFireDragonSnap use the same jump, lift and recovery gates.
/// <summary>穿越攻击共用的起跳、挑起目标和落地时序，子类安排各自的特效。</summary>
internal abstract class DashLiftPlayback(SkillContext cast) : SkillPlayback(cast)
{
    protected const double Launch = 0.1;
    private const float Lift = 150;
    private double _turn, _land, _returnDuration;
    private bool _launched, _returning, _landed;
    private Sprite2D? _shadow;

    protected abstract void ScheduleEffects(double hit, double land);

    protected sealed override double Schedule()
    {
        var travel = Math.Max(0.001, Cast.Caster.DistanceTo(Cast.Primary) / Cast.Scale / 660);
        var hit = Launch + travel;
        _shadow = Cast.Player.LandingShadow(Cast.Primary);
        // 0x63234d and 0x632467 use the target's normal movement speed.
        var liftTime = Lift / 360.0;
        _turn = hit + liftTime;
        _land = _turn + liftTime;
        _returnDuration = Math.Max(0.001, Cast.Primary.DistanceTo(Cast.Home) / Cast.Scale / 1000);
        FinishAt = Math.Max(_land, _turn + _returnDuration);
        ScheduleEffects(hit, _land);
        // Apply the lifted pose after the normal hit reaction has been dispatched.
        Impact += () =>
        {
            if (Cast.Views.Count > 0 && Elapsed < _land) Cast.Views[0].PlayAction(BattlePose.Down, _land - Elapsed);
        };
        return hit;
    }

    protected override void Update()
    {
        if (Elapsed < Launch) return;
        if (Cast.Actor is { } actor)
        {
            if (!_launched)
            {
                _launched = true;
                actor.PlayAction(BattlePose.Dash, _turn - Elapsed);
            }
            if (Elapsed >= _turn && !_returning)
            {
                _returning = true;
                actor.PlayAction(BattlePose.Airborne, _returnDuration);
            }
            var back = Elapsed >= _turn;
            var duration = back ? _returnDuration : HitAt - Launch;
            var t = (float)Math.Clamp((Elapsed - (back ? _turn : Launch)) / duration, 0, 1);
            actor.Position = (back ? Cast.Primary.Lerp(Cast.Home, t) : Cast.Caster.Lerp(Cast.Primary, t))
                + Vector2.Up * BattleFxPlayer.ArcHeight(t) * Cast.Scale;
        }
        if (Elapsed < HitAt) return;
        if (_shadow != null) _shadow.Visible = Elapsed < _land;
        if (Cast.Views.Count > 0)
        {
            var target = Cast.Views[0];
            var height = Math.Max(0, Lift - (float)Math.Abs(Elapsed - _turn) * 360);
            target.SkillMotion.Position = Vector2.Up * height * Cast.Scale;
            if (!_landed && Elapsed >= _land)
            {
                _landed = true;
                target.SkillMotion.Position = Vector2.Zero;
                target.PlayAction(BattlePose.Hurt, 0.26);
            }
        }
    }

    internal override void Cleanup()
    {
        if (GodotObject.IsInstanceValid(_shadow)) _shadow!.Visible = false;
        if (Cast.Actor is { } actor && GodotObject.IsInstanceValid(actor)) actor.Position = Cast.Home;
        base.Cleanup();
    }
}
