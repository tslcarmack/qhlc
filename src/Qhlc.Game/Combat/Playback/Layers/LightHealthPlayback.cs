namespace Qhlc.Game;

/// <summary>光系恢复图层，命中点与治疗显示同步。</summary>
internal class LightHealthPlayback(SkillContext cast) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        Emit(Cast.Strip(10819), Cast.Caster, 0);
        Emit(Cast.Strip(10820), Cast.Caster, 0);
        const double start = 0.8;
        ReleaseSound = start;
        PlayImpactSound = false;
        // 0x685348 gates both upper layers on completion of the first target strip.
        foreach (var target in Cast.Targets)
        {
            var next = start + Emit(Cast.Strip(10821), target, start);
            Emit(Cast.Strip(10822) with { Y = -30 }, target, next);
            Emit(Cast.Strip(10823) with { Y = -30 }, target, next);
        }
        return start;
    }
}
