using Godot;

namespace Qhlc.Game;

/// <summary>在主体图条到达指定帧时叠加命中图层。</summary>
internal class FrameHitPlayback(SkillContext cast, int body, int frame, int hit, int x, int y,
    int? delayMs = null, int? sealX = null) : ElementPlayback(cast, delayMs, sealX)
{
    protected override double Release(Vector2 target, double start)
    {
        var animation = Cast.Strip(body);
        Emit(animation, target, start);
        var at = start + frame * animation.Interval / 1000.0;
        Emit(Cast.Strip(hit) with { X = x, Y = y }, target, at);
        return at;
    }
}
