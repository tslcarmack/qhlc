using Godot;

namespace Qhlc.Game;

/// <summary>飞炎剑的穿越、二次受击表现及归位。</summary>
internal class FlyFirePlayback(SkillContext cast) : SkillPlayback(cast)
{
    private const double Opening = 0.5;
    private Vector2 _far, _near;
    private double _cross, _secondHit, _return;
    private int _phase;
    private bool _secondReaction;

    protected override double Schedule()
    {
        // TFlyFire 0x631908 / 0x631b44: selectors 2 and 1 place the actor
        // directly on opposite sides. Only the trip home has a travel time.
        var offset = (Cast.Forward * 60).Round() * Cast.Scale;
        _far = Cast.Primary + offset;
        _near = Cast.Primary - offset;
        var flash = Cast.Strip(10092);
        Emit(flash, Cast.Caster, 0);
        Emit(flash, _far, Opening);
        PlayImpactSound = false;
        var firstHit = Opening + Cast.StrikeSeconds;
        _cross = Strike(firstHit, Cast.Team == 0);
        Cast.Player.AddParticle(flash, _near, _cross, scale: Cast.Scale, fadeOut: 0.5);
        _secondHit = _cross + Cast.StrikeSeconds;
        _return = Strike(_secondHit, Cast.Team != 0);
        FinishAt = _return + Math.Max(0.001, _near.DistanceTo(Cast.Home) / Cast.Scale / 1000);
        return firstHit;
    }

    private double Strike(double at, bool left)
    {
        var blade = Cast.Strip(left ? 10149 : 10148) with { X = left ? -60 : 30 };
        var duration = Cast.Player.AddParticle(blade, Cast.Primary, at, scale: Cast.Scale,
            fadeOut: blade.Frames * blade.Interval / 1000.0);
        Emit(Cast.Strip(10133), Cast.Primary, at);
        ImpactSounds.Add(at);
        return at + duration;
    }

    protected override void Update()
    {
        if (Elapsed < Opening) return;
        // The first reaction comes from the battle's single damage resolution.
        if (!_secondReaction && Elapsed >= _secondHit && Cast.Views.Count > 0)
        {
            _secondReaction = true;
            Cast.Views[0].PlayAction(BattlePose.Hurt, 0.26);
        }
        if (Cast.Actor is not { } actor) return;
        var phase = Elapsed < _cross ? 1 : Elapsed < _return ? 2 : 3;
        if (_phase != phase)
        {
            _phase = phase;
            if (phase == 3) actor.PlayAction(BattlePose.Airborne, FinishAt - Elapsed);
            else
            {
                actor.Position = phase == 1 ? _far : _near;
                actor.RestartStrike(phase == 1, (phase == 1 ? _cross : _return) - Elapsed);
            }
        }
        if (phase != 3) return;
        var t = (float)Math.Clamp((Elapsed - _return) / (FinishAt - _return), 0, 1);
        actor.Position = _near.Lerp(Cast.Home, t) + Vector2.Up * BattleFxPlayer.ArcHeight(t) * Cast.Scale;
    }

    internal override void Cleanup()
    {
        if (Cast.Actor is { } actor && GodotObject.IsInstanceValid(actor)) actor.Position = Cast.Home;
        base.Cleanup();
    }
}
