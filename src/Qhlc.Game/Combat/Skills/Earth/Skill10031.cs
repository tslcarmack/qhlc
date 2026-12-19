using Godot;

namespace Qhlc.Game;

/// <summary>金鐘罩（10031）：友方单体，为目标施加护盾。</summary>
/// <remarks>TGoldShield 0x665227..0x6653b1：在目标上方成形，垂直下落后响 WA0091.wav，末帧停留 300 毫秒。</remarks>
internal sealed class Skill10031(SkillContext cast) : ElementPlayback(cast, 800, 6)
{
    protected override double Release(Vector2 target, double start)
    {
        var shield = Cast.Strip(10501);
        var above = target + Vector2.Up * 100 * Cast.Scale;
        var launch = start + Emit(shield, above, start);
        var hit = Fly(shield with { Mode = 3, First = 9, Interval = 30, Bottom = 45, PixelsPerMs = 0.2 }, above, target, launch);
        Emit(shield with { First = 18, Bottom = 45 }, target, hit, 0.3);
        return hit;
    }
}
