using Godot;

namespace Qhlc.Game;

/// <summary>流星鐵砲（10029）：敌方最多 3 人，造成伤害。</summary>
/// <remarks>TShootingStarShell 0x663f77..0x66424a：按方向装炮响 WA0084.wav，第五帧齐射，落地响 WA0066.wav。各弹道按主弹到达时间同步。</remarks>
internal sealed class Skill10029(SkillContext cast) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        Emit(Cast.Strip(10080) with { X = 6 }, Cast.Caster, 0);
        var left = Cast.Team == 0;
        var cannon = Cast.Strip(left ? 10451 : 10452);
        Emit(cannon with { X = left ? 70 : -35 }, Cast.Caster, 0);
        ReleaseSound = 0;
        var launch = 5 * cannon.Interval / 1000.0;
        // 0x663ca8：用炮座到主目标的直线距离同步三弹，绘制时才把炮口抬高 70 像素。
        var basePoint = Cast.Caster + (left ? new Vector2(40, -50) : new Vector2(0, -30)) * Cast.Scale;
        var origin = basePoint + Vector2.Up * 70 * Cast.Scale;
        var flight = Math.Max(0.05, Math.Round(basePoint.DistanceTo(Cast.Primary) / Cast.Scale) / 460.0);
        var impact = launch + flight;
        var side = (new Vector2(1, -0.4925f).Normalized() * 75).Round() * Cast.Scale;
        Vector2[] points = [Cast.Primary, Cast.Primary + side, Cast.Primary - side];
        var shell = Cast.Strip(10449);
        foreach (var point in points.Take(Cast.Targets.Count))
            Cast.Player.AddParticle(shell, point, launch, origin, flight, scale: Cast.Scale);
        foreach (var target in Cast.Targets)
            Emit(shell with { Mode = 1, X = 6, Y = 7 }, target, impact);
        // 0x664288：扬尘固定占用 6、7、8 三个槽，60 毫秒是帧间隔，不是起播延迟。
        foreach (var point in points) Emit(Cast.Strip(10016), point, impact);
        React(impact, 0.56, Cast.Forward * 32, 26);
        return impact;
    }
}
