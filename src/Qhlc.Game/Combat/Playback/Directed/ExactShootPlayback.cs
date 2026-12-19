namespace Qhlc.Game;

/// <summary>定向射击的发射与命中时间轴。</summary>
internal class ExactShootPlayback(SkillContext cast) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        const double hit = 0.9;
        foreach (var target in Cast.Targets)
        {
            Emit(Cast.Strip(10320) with { X = 5 }, target, 0, hit);
            Emit(Cast.Strip(10329) with { X = 5 }, target, hit);
            Emit(Cast.Strip(10330) with { X = 5 }, target, hit);
            Emit(Cast.Strip(10295) with { X = 60 }, target, hit);
            var arrow = Cast.Team == 0 ? Cast.Strip(10335) with { X = 20 } : Cast.Strip(10336) with { X = -15, Y = -20 };
            Emit(arrow, target, hit, 1);
        }
        FinishAt = hit + 1;
        return hit;
    }
}
