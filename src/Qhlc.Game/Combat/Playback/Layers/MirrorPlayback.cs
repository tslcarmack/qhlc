using Godot;

namespace Qhlc.Game;

/// <summary>法阵释放后的镜面图层。</summary>
internal class MirrorPlayback(SkillContext cast) : SealPlayback(cast)
{
    protected override void OnRelease(Vector2 target, double at)
    {
        var mirror = Cast.Strip(10142);
        Emit(Cast.Team == 0 ? mirror with { X = -20, Y = 35 } : mirror with { X = 15, Y = 55 }, target, at);
    }
}
