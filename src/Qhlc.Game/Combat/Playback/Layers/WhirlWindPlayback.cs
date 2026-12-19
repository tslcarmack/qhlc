namespace Qhlc.Game;

/// <summary>从施法者向各目标发出旋风图层。</summary>
internal class WhirlWindPlayback(SkillContext cast) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        Emit(Cast.Strip(10077), Cast.Caster, 0);
        const double launch = 0.8;
        ReleaseSound = launch;
        PlayImpactSound = false;
        return Cast.Targets.Max(target => Fly(Cast.Strip(BattleFxPlayer.Whirlwind), Cast.Caster, target, launch));
    }
}
