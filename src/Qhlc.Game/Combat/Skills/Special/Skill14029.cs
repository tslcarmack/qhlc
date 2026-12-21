using Godot;

namespace Qhlc.Game;

/// <summary>吉普賽投彈（14029）：敌方单体，使目标迟缓。</summary>
/// <remarks>
/// 法阵持续一千二百毫秒后投出，接触时展开落点层。
/// 对照 TStool1。
/// </remarks>
internal sealed class Skill14029(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10079);
        var hit = Volley(1.2, 10253);
        Each(hit, 10019);
        return hit;
    }
}
