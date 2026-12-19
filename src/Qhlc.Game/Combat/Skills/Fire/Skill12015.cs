namespace Qhlc.Game;

/// <summary>白虹貫日（12015）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 原位蓄光 100 毫秒后随光弧突进，击飞目标并跳回原位。接触和目标落地时各响一次。
/// 原表现类：TThrough。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill12015(SkillContext cast) : DashLiftPlayback(cast)
{
    protected override void ScheduleEffects(double hit, double land)
    {
        var light = Cast.Strip(10110);
        Emit(light, Cast.Caster, 0, Launch);
        Cast.Player.AddParticle(light with { Mode = 4 }, Cast.Primary, Launch, Cast.Caster, hit - Launch,
            fadeIn: Math.Min(hit - Launch, 0.2), scale: Cast.Scale);
        Cast.Player.AddParticle(light, Cast.Primary, hit, scale: Cast.Scale, fadeOut: 0.5);
        ImpactSounds.Add(land);
    }
}
