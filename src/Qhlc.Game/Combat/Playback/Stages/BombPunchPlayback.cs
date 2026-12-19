using Godot;

namespace Qhlc.Game;

/// <summary>拳击的出招、命中与动作复位。</summary>
internal class BombPunchPlayback(SkillContext cast) : SkillPlayback(cast)
{
    private const double Launch = 0.4;
    private const double Beat = 0.5;
    private const double Speed = 1.35;
    private Vector2 _contact, _exit, _entry;
    private double _entryAt;
    private int _phase;

    protected override double Schedule()
    {
        var flash = Cast.Strip(10092);
        Emit(flash, Cast.Caster, 0);
        _contact = Cast.Primary - (Cast.Forward * 60).Round() * Cast.Scale;
        var hit = Launch + Cast.Player.FlightTime(Cast.Caster, _contact, Speed);
        Cast.Player.AddParticle(flash with { Mode = 3, Interval = 30 }, _contact, Launch, Cast.Caster,
            Cast.Player.FlightTime(Cast.Caster, _contact, 1.3), scale: Cast.Scale);
        PlayImpactSound = false;
        ImpactSounds.Add(Launch);
        var spark = Cast.Strip(10407);
        Emit(spark with { X = Random.Shared.Next(30), Y = Random.Shared.Next(40) }, Cast.Primary, hit);
        Emit(spark with { X = -Random.Shared.Next(30), Y = -Random.Shared.Next(40), Interval = 300 }, Cast.Primary, hit);
        Emit(spark with { X = Random.Shared.Next(20), Y = Random.Shared.Next(40), Interval = 400 }, Cast.Primary, hit);
        Emit(Cast.Strip(10373), Cast.Primary, hit + Beat);
        FollowSounds.Add(hit + Beat);
        var blast = hit + 2 * Beat;
        ThirdSound = blast;
        Emit(Cast.Strip(10274), Cast.Primary, blast);
        Emit(Cast.Strip(10133), Cast.Primary, blast);
        Emit(Cast.Strip(10283), _contact, blast);

        // 0x661e7f / 0x661ecb: exit above the contact point, re-enter above home.
        _exit = new Vector2(_contact.X, Cast.Field(0, -10).Y);
        _entry = new Vector2(Cast.Home.X, _exit.Y);
        _entryAt = blast + Cast.Player.FlightTime(_contact, _exit, Speed);
        FinishAt = _entryAt + Cast.Player.FlightTime(_entry, Cast.Home, Speed);
        return hit;
    }

    protected override void Update()
    {
        if (Elapsed < Launch) return;
        var blast = HitAt + 2 * Beat;
        var phase = Elapsed < HitAt ? 1 : Elapsed < HitAt + Beat ? 2 : Elapsed < blast ? 3 : 4;
        if (_phase != phase)
        {
            _phase = phase;
            if (phase == 2) Cast.Actor?.RestartStrike(false, 2 * Beat);
            if (phase >= 3 && Cast.Views.Count > 0) Cast.Views[0].PlayAction(BattlePose.Hurt, 0.26);
            if (phase == 4) Cast.Actor?.PlayAction(BattlePose.Airborne, FinishAt - Elapsed);
        }
        if (Cast.Actor is not { } actor) return;
        float Progress(double from, double to) => (float)Math.Clamp((Elapsed - from) / (to - from), 0, 1);
        actor.Position = Elapsed < HitAt ? Cast.Caster.Lerp(_contact, Progress(Launch, HitAt))
            : Elapsed < blast ? _contact : Elapsed < _entryAt ? _contact.Lerp(_exit, Progress(blast, _entryAt))
            : _entry.Lerp(Cast.Home, Progress(_entryAt, FinishAt));
    }

    internal override void Cleanup()
    {
        if (Cast.Actor is { } actor && GodotObject.IsInstanceValid(actor)) actor.Position = Cast.Home;
        base.Cleanup();
    }
}
