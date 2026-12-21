using Godot;

namespace Qhlc.Game;

/// <summary>护盾先直落再切换抛物线，落地定在第十二帧并同步展开脚下两层光效。</summary>
internal abstract class DescendingShieldPlayback(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        var parts = Cast.Program.Spawns;
        var shield = parts[Face(0, 1)];
        const double half = 0.36;
        foreach (var target in Cast.Targets)
        {
            var high = target + Vector2.Up * 260 * Cast.Scale;
            var middle = target + Vector2.Up * 110 * Cast.Scale;
            Cast.Player.AddParticle(shield with { Mode = 3 }, middle, 0, high, half, scale: Cast.Scale);
            Cast.Player.AddParticle(shield with { Mode = 4 }, target, half, middle, half, scale: Cast.Scale);
            Emit(shield with { First = 12, Last = 12, Mode = 1 }, target, 2 * half, 1);
            Emit(parts[2], target, 2 * half);
            Emit(parts[3], target, 2 * half);
        }
        return 2 * half;
    }
}
