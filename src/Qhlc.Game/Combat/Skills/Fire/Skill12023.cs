using Godot;

namespace Qhlc.Game;

/// <summary>熾燄無二（12023）：敌方最多 5 人，造成伤害。</summary>
/// <remarks>
/// 火阵、蓄火与双层烈焰各隔半秒，八百毫秒后叠加三层爆燃。
/// 对照 TFireInferno。
/// </remarks>
internal sealed class Skill12023(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10078);
        Show(Cast.Caster, 0.5, 10290);
        Each(1, 10037, 10055);
        Each(1.8, 10274, 10127, 10133);
        React(1.8, 0.58, Cast.Forward * 29, 24, true);
        return 1.8;
    }
}
