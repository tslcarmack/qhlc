using Godot;

namespace Qhlc.Game;

/// <summary>投石巨車（20037）：敌方最多 6 人，造成伤害。</summary>
/// <remarks>
/// 二百三十毫秒后按阵营抛出巨石，抵达后先定帧再倒放冲击层。
/// 对照 TBigThrowCar。声音调用：WB0011.WAV。
/// </remarks>
internal sealed class Skill20037(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        var hit = Volley(0.23, Face(10703, 10704));
        Each(hit, 10121, 10466);
        foreach (var target in Cast.Targets)
            Emit(Layer(10466) with { First = 6, Last = 1 }, target, hit + 0.36);
        Each(hit + 0.36, 10000);
        React(hit, 0.75, Cast.Forward * 44, 38, true);
        return hit;
    }
}
