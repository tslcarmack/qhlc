namespace Qhlc.Game;

/// <summary>攻城射击的多发图层，以首发命中触发结算。</summary>
internal class SiegeShotPlayback(SkillContext cast) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        var bolt = Cast.Program.Style == "TBoltCar";
        var projectile = Cast.Strip(bolt ? (Cast.Team == 0 ? 10072 : 10073) : 10011);
        var burst = Cast.Strip(bolt ? 10040 : 10016);
        ReleaseSound = 0;
        PlayImpactSound = false;
        var first = double.PositiveInfinity;
        foreach (var target in Cast.Targets)
        {
            var arrival = Fly(projectile, Cast.Caster, target, 0);
            ImpactSounds.Add(arrival);
            Emit(burst with { X = Random.Shared.Next(50), Y = Random.Shared.Next(50) }, target, arrival);
            first = Math.Min(first, arrival);
        }
        return first;
    }
}
