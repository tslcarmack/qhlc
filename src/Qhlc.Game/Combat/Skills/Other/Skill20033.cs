using Godot;

namespace Qhlc.Game;

/// <summary>絕望之劍（20033）：敌方最多 2 人，造成伤害。</summary>
/// <remarks>
/// 第二帧出剑，逐帧定格一百五十毫秒，再播放第四至第六帧。
/// 对照 TSwordBreath。
/// </remarks>
internal sealed class Skill20033(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10706);
        var sword = Layer(10707);
        foreach (var target in Cast.Targets)
        {
            for (var frame = 1; frame <= 3; frame++)
                Emit(sword with { First = frame, Last = frame }, target, 0.3 + (frame - 1) * 0.15, 0.15);
            Emit(sword with { First = 4, Last = 6, Mode = 2, Interval = 120 }, target, 0.75);
        }
        React(0.75, 0.48, Cast.Forward * 32, 12);
        return 0.75;
    }
}
