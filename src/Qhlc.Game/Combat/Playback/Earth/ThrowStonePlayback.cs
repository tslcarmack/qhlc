using Godot;

namespace Qhlc.Game;

/// <summary>协调投石车入场、投掷和落点反馈，结束后清理车体表现。</summary>
internal class ThrowStonePlayback(SkillContext cast, ThrowStoneCart cart) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        var seal = Cast.Strip(10080) with { X = 6 };
        var charge = Emit(seal, Cast.Caster, 0);
        if (!cart.Prepare(Cast.Caster, Cast.Team, Cast.Scale))
        {
            Cast.Player.LastSource = "missing-cart";
            GD.PushWarning("ThrowStone: missing NPC 21001 animation in 001.jma:1024");
            return charge;
        }
        // 0x620780: keep empty lanes visible without creating extra damage targets.
        var side = (new Vector2(1, -0.4925f).Normalized() * 75).Round() * Cast.Scale;
        var left = Cast.Primary + side;
        var right = Cast.Primary - side;
        foreach (var neighbour in Cast.Targets.Skip(1))
        {
            if ((neighbour - Cast.Primary).Dot(side) > 0) left = neighbour;
            else right = neighbour;
        }
        var stone = Cast.Strip(10011);
        var dust = Cast.Strip(10016) with { X = -10, Y = 40 };
        var flight = Cast.Player.FlightTime(cart.Launch, Cast.Primary, stone.PixelsPerMs);
        var impact = cart.Release + flight;
        ReleaseSound = cart.Release;
        foreach (var point in new[] { Cast.Primary, left, right })
        {
            Cast.Player.AddParticle(stone, point, cart.Release, cart.Launch, flight, scale: Cast.Scale);
            FinishAt = impact + Emit(dust, point, impact);
        }
        cart.Play(0, FinishAt);
        return impact;
    }

    protected override void Update() => cart.Update(Elapsed);
    internal override void Cleanup()
    {
        if (GodotObject.IsInstanceValid(cart.Sprite)) cart.Update(double.PositiveInfinity);
        base.Cleanup();
    }
}
