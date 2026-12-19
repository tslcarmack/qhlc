using Godot;

namespace Qhlc.Game;

/// <summary>金鐘罩（10031）：保护一名友方免受直接攻击。落地后由人物状态图层接管金钟。</summary>
/// <remarks>TGoldShield 0x665227..0x6653b1：在目标上方成形，垂直下落后响 WA0091.wav，末帧停留 300 毫秒。</remarks>
internal sealed class Skill10031(SkillContext cast) : ElementPlayback(cast, 800, 6)
{
    /// <summary>施法收尾和持续护盾共用落地帧与脚底偏移，避免交接时金钟跳位。</summary>
    internal static FxCatalog.Spawn Landed(FxCatalog.Spawn shield) => shield with { First = 18, Last = 18, Bottom = 45 };

    protected override double Release(Vector2 target, double start)
    {
        var shield = Cast.Strip(10501);
        var above = target + Vector2.Up * 100 * Cast.Scale;
        var launch = start + Emit(shield, above, start);
        var hit = Fly(shield with { Mode = 3, First = 9, Interval = 30, Bottom = 45, PixelsPerMs = 0.2 }, above, target, launch);
        Emit(Landed(shield), target, hit, 0.3);
        return hit;
    }
}
