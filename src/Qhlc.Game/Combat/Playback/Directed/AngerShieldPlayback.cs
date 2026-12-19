namespace Qhlc.Game;

/// <summary>在护盾动画结束时触发命中反馈。</summary>
internal class AngerShieldPlayback(SkillContext cast) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        const double duration = 0.8;
        var shield = Cast.Strip(Cast.Team == 0 ? 10523 : 10522);
        foreach (var target in Cast.Targets)
        {
            Emit(Cast.Strip(10434), target, 0, duration);
            Emit(shield, target, 0, duration);
        }
        return duration;
    }
}
