using Godot;

namespace Qhlc.Game;

/// <summary>火焰图层随法阵释放启动，在释放点触发命中。</summary>
internal class BlazeFlamePlayback(SkillContext cast) : ElementPlayback(cast)
{
    protected override double Release(Vector2 target, double start)
    {
        var flame = Cast.Strip(10069) with { X = -18, Y = -30 };
        var spark = Cast.Strip(10068) with { X = 10 };
        var point = target + Vector2.Left * 18 * Cast.Scale;
        Fly(Cast.Strip(10037), point, target + Vector2.Up * 400 * Cast.Scale, start);
        var at = start;
        for (var wave = 0; wave < 3; wave++)
        {
            Emit(spark, target, at);
            var duration = Emit(flame, target, at);
            if (wave == 2) Emit(Cast.Strip(10133), target, at);
            at += duration;
        }
        return start;
    }
}
