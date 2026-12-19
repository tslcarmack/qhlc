using Godot;

namespace Qhlc.Game;

/// <summary>砂瀑擒（10033）：敌方单体，束缚目标，限制行动。</summary>
/// <remarks>TGravelSeize 0x66d06c..0x66d140：两层砂瀑同步夹击，起砂响 WB0020.WAV，第十帧束缚。</remarks>
internal sealed class Skill10033(SkillContext cast) : ElementPlayback(cast, 800, 6)
{
    protected override double Release(Vector2 target, double start)
    {
        ReleaseSound = start;
        PlayImpactSound = false;
        var sand = Cast.Strip(10547);
        Emit(sand, target, start);
        Emit(Cast.Strip(10546), target, start);
        return start + 10 * sand.Interval / 1000.0;
    }
}
