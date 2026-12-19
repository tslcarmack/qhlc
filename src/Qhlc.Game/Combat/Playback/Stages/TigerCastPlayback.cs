namespace Qhlc.Game;

/// <summary>分阶段安排起手动作与目标命中。</summary>
internal class TigerCastPlayback(SkillContext cast) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        // The two 400ms charging sounds run while the opening strip plays.
        var charged = Emit(Cast.Strip(10141) with { X = 100 }, Cast.Caster, 0);
        ReleaseSound = 0;
        RepeatedSounds.Add(0.4);
        PlayImpactSound = false;
        ImpactSounds.Add(charged);
        var muzzle = Cast.Strip(10696) with { X = 110 };
        Emit(muzzle, Cast.Caster, charged);
        var beam = charged + 3 * muzzle.Interval / 1000.0;
        Emit(Cast.Strip(10492) with { X = 350 }, Cast.Caster, beam);
        SecondSound = beam;
        var hit = beam + 0.3;
        foreach (var target in Cast.Targets) Emit(Cast.Strip(10697) with { X = 10, Y = -10 }, target, hit, 1);
        return hit;
    }
}
