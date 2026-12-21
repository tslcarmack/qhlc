using Godot;

namespace Qhlc.Game;

/// <summary>破空閃（21004）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 两侧刀光按各自帧速交错，三百五十毫秒后第二波反向闪击。
/// 对照 TRuptureSky。
/// </remarks>
internal sealed class Skill21004(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10283);
        foreach (var target in Cast.Targets)
        {
            foreach (var side in new[] { -1, 1 })
            {
                var offset = Vector2.Right * side * 22 * Cast.Scale;
                foreach (var id in new[] { 10342, 10349 })
                {
                    Emit(Layer(id) with { Interval = side < 0 ? 50 : 60 }, target + offset, 0);
                    Emit(Layer(id) with { Interval = side < 0 ? 60 : id == 10342 ? 30 : 50 }, target - offset, 0.35);
                }
            }
        }
        React(0.35, 0.6, Cast.Forward * 29, 17);
        return 0.35;
    }
}
