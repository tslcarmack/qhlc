using Godot;

namespace Qhlc.Game;

/// <summary>法阵释放后的镜面图层。</summary>
internal class MirrorPlayback(SkillContext cast) : SealPlayback(cast)
{
    /// <summary>施放与反弹共用面朝攻击方的锚点，反弹只显示最后一帧。</summary>
    internal static FxCatalog.Spawn Face(FxCatalog.Spawn mirror, int team) =>
        team == 0 ? mirror with { X = -20, Y = 35 } : mirror with { X = 15, Y = 55 };

    protected override void OnRelease(Vector2 target, double at)
    {
        Emit(Face(Cast.Strip(10142), Cast.Team), target, at);
    }
}
