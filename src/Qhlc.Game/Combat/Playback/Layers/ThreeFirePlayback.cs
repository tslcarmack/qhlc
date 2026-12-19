using Godot;

namespace Qhlc.Game;

/// <summary>法阵释放后的多重火焰图层。</summary>
internal class ThreeFirePlayback(SkillContext cast) : SealPlayback(cast)
{
    protected override void OnRelease(Vector2 target, double at)
    {
        // Slots 2, 3 and 4 start together but advance independently.
        var flame = Cast.Strip(10108);
        Emit(flame with { X = 20, Y = -10 }, target, at);
        Emit(flame with { Interval = 130 }, target, at);
        Emit(flame with { Interval = 110, X = -20 }, target, at);
    }
}
