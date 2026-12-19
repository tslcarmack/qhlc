using Godot;

namespace Qhlc.Game;

/// <summary>無間震波（10027）：敌方单体，造成伤害。</summary>
/// <remarks>TWeightlessWave 0x660be3..0x660f88：蓄力、震波与三层尘尾、二次冲击。最终爆裂响 WB0011.wav（默认选择器）。</remarks>
internal sealed class Skill10027(SkillContext cast) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        Emit(Cast.Strip(10080) with { X = 6 }, Cast.Caster, 0);
        var wave = Cast.Strip(10363);
        var launch = Emit(wave, Cast.Caster, 0);
        Emit(Cast.Strip(10147), Cast.Caster, 0, launch);
        Fly(Cast.Strip(10063), Cast.Caster + Vector2.Up * 30 * Cast.Scale, Cast.Primary + Vector2.Up * 10 * Cast.Scale, launch);
        var arrival = Fly(Cast.Strip(10364), Cast.Caster, Cast.Primary, launch);
        var dust = Cast.Strip(10016);
        Fly(dust, Cast.Caster, Cast.Primary, launch);
        Fly(dust with { Last = 10, PixelsPerMs = 0.35 }, Cast.Caster, Cast.Primary, launch);
        Fly(dust with { First = 6, PixelsPerMs = 0.3 }, Cast.Caster, Cast.Primary, launch);
        var hit = arrival + Emit(wave with { First = 1 }, Cast.Primary, arrival);
        Emit(Cast.Strip(10439), Cast.Primary, hit);
        Emit(Cast.Strip(10090), Cast.Primary, hit);
        Emit(Cast.Strip(10008), Cast.Primary, hit);
        React(hit, 0.78, Cast.Forward * 56, 32, fall: true);
        FinishAt = hit + 0.8;
        return hit;
    }
}
