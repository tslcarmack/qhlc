using Godot;

namespace Qhlc.Game;

/// <summary>靈鏡（10026）：友方单体，使目标能够将负面状态反射给施加者。</summary>
/// <remarks>TSoulMirror（0x6564e8）：起手 800 毫秒后按阵营在目标身前展开，音效沿用 WB0016.WAV。</remarks>
internal sealed class Skill10026(SkillContext cast) : ElementPlayback(cast, 800, 6)
{
    protected override double Release(Vector2 target, double start)
    {
        var mirror = Cast.Strip(10284);
        Emit(Cast.Team == 0 ? mirror with { X = -30, Y = 5 } : mirror with { X = 30, Y = 30 }, target, start);
        return start;
    }
}
