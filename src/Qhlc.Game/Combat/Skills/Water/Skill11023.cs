using Godot;

namespace Qhlc.Game;

/// <summary>霜寒凍裂（11023）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 半秒后两道冰流同时飞向目标，抵达时转为静态冻结，八百毫秒后迸裂。
/// 对照 TSnowWintwer。
/// </remarks>
internal sealed class Skill11023(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10070);
        var hit = Volley(0.5, 10288, 10289);
        foreach (var target in Cast.Targets)
        {
            Emit(Layer(10288) with { Mode = 1 }, target, hit);
            Emit(Layer(10289) with { Mode = 1, Interval = 30 }, target, hit);
        }
        Each(hit + 0.8, 10286);
        React(hit + 0.8, 0.52, Cast.Forward * 21, 16);
        return hit;
    }
}
