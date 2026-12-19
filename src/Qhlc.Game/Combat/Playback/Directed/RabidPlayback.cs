using Godot;

namespace Qhlc.Game;

/// <summary>连续发射六道斩击，以首次命中触发结算。</summary>
internal class RabidPlayback(SkillContext cast) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        Emit(Cast.Strip(10078) with { X = 5 }, Cast.Caster, 0);
        var slash = Cast.Strip(Cast.Team == 0 ? 10114 : 10113);
        var burst = Cast.Strip(10133);
        PlayImpactSound = false;
        // Slots 2..7 fire before the arrival loop reads them in slot order.
        const int slots = 6;
        const double launch = 0.8, spacing = 0.1;
        var next = launch + (slots - 1) * spacing;
        var bucket = Math.Max(1, (int)Math.Round(100.0 / Cast.Targets.Count));
        for (var i = 0; i < slots; i++)
        {
            // The first pass covers each selected actor. Extra slots choose an
            // actor independently, then fly through it rather than stopping at its feet.
            var index = i < Cast.Targets.Count ? i : Math.Min(Random.Shared.Next(100) / bucket, Cast.Targets.Count - 1);
            var target = Cast.Targets[index];
            var through = Cast.Team == 0 ? new Vector2(-100, Random.Shared.Next(-150, -50))
                                        : new Vector2(100, Random.Shared.Next(-50, 100));
            var arrival = Fly(slash, Cast.Caster, target + through * Cast.Scale, launch + spacing * i);
            next = Math.Max(next, arrival);
            Emit(burst, target, next);
            ImpactSounds.Add(next);
        }
        return ImpactSounds[0];
    }
}
