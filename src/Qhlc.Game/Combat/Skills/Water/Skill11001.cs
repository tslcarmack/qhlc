using Godot;

namespace Qhlc.Game;

/// <summary>水淹術（11001）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 水阵结束后才在受击者站位起浪，水流推开实际受伤的角色。
/// 对照 TFlood。声音调用：WB0011.WAV。
/// </remarks>
internal sealed class Skill11001(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10070);
        foreach (var target in Cast.Targets) Emit(Layer(10048), target, 1, 0.8);
        React(1, 0.8, Cast.Forward * 32, 10);
        return 1;
    }
}
