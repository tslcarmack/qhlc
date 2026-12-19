namespace Qhlc.Game;

/// <summary>风系投射物的移动和命中反馈。</summary>
internal class WindProjectilePlayback(SkillContext cast) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        var launch = Emit(Cast.Strip(10077), Cast.Caster, 0);
        ReleaseSound = launch;
        var storm = Cast.Program.Style == "TCrazyWind";
        var gust = Cast.Program.Spawns.Single(s => s.Mode == 3);
        var hit = launch + Cast.Targets.Max(t => Cast.Player.FlightTime(Cast.Caster, t, gust.PixelsPerMs));
        foreach (var target in Cast.Targets)
        {
            var travel = Cast.Player.FlightTime(Cast.Caster, target, gust.PixelsPerMs);
            Fly(gust, Cast.Caster, target, hit - travel);
            if (storm) Emit(Cast.Strip(10136), target, hit);
        }
        return hit;
    }
}
