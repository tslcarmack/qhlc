using Godot;

namespace Qhlc.Game;

/// <summary>刀劍深淵（21017）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 剑阵正放后倒收，剑飞向目标，落点按方向播放穿刺、停顿、拔剑。
/// 对照 TSwordHell。声音调用：WB0019.WAV、WB0020.WAV。
/// </remarks>
internal sealed class Skill21017(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10103, 10675, 10250);
        ReleaseSound = 0;
        Show(Cast.Caster, 0.2, 10250);
        Emit(Layer(10103) with { First = 4, Last = 1 }, Cast.Caster, 0.2);
        RepeatedSounds.Add(0.4);
        var hit = Fly(Layer(10675) with { Mode = 4 }, Cast.Caster, Center, 0.4);
        var thrust = Layer(Face(10677, 10676));
        foreach (var target in Cast.Targets)
        {
            Emit(thrust, target, hit);
            Emit(thrust with { Last = 1, Interval = 100, Mode = 2 }, target, hit + 0.25);
            Emit(thrust with { First = 6, Last = 7, Interval = 100, Mode = 2 }, target, hit + 0.35);
        }
        Each(hit, 10250);
        Each(hit + 0.25, 10250);
        ImpactSounds.Add(hit + 0.25);
        React(hit, 0.66, Cast.Forward * 20, 36, true);
        return hit;
    }
}
