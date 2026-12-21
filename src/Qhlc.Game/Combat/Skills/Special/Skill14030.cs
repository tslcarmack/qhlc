using Godot;

namespace Qhlc.Game;

/// <summary>吉普賽壓頂（14030）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 八百毫秒抛出，落地后物体停留并扬尘。
/// 对照 TStool2。声音调用：WB0011.WAV。
/// </remarks>
internal sealed class Skill14030(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10079);
        var hit = Volley(0.8, 10254);
        Each(hit, 10254, 10016);
        React(hit, 0.48, Cast.Forward * 18, 14, true);
        return hit;
    }
}
