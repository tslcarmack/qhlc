using Godot;

namespace Qhlc.Game;

/// <summary>狂龍噬日（12022）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 原位出现龙影，100 毫秒后随龙影沿弧线突进，抵达目标时切换为噬咬效果。目标被挑空 150 像素后落地，施法者跳回原位。只在突进时发声。
/// 原表现类：TFireDragonSnap。音效：WA0065.wav。
/// </remarks>
internal sealed class Skill12022(SkillContext cast) : DashLiftPlayback(cast)
{
    protected override void ScheduleEffects(double hit, double land)
    {
        var dragon = Cast.Strip(10291);
        Emit(dragon with { Y = 60 }, Cast.Caster, 0, Launch);
        // 0x64f413 precedes the flight. Both later reactions are silent.
        ReleaseSound = Launch;
        PlayImpactSound = false;
        var origin = Cast.Caster + Vector2.Right * 30 * Cast.Scale;
        Cast.Player.AddParticle(dragon with { Mode = 4, Bottom = 0, Y = 60 }, Cast.Primary,
            Launch, origin, hit - Launch, fadeIn: Math.Min(hit - Launch, 0.2), scale: Cast.Scale);
        Cast.Player.AddParticle(Cast.Strip(10292) with { Y = 60 }, Cast.Primary, hit,
            scale: Cast.Scale, fadeOut: 0.5);
    }
}
