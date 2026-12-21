using Godot;

namespace Qhlc.Game;

/// <summary>魅毒風（21008）：敌方单体，造成伤害并施加中毒。</summary>
/// <remarks>
/// 风阵与毒气同时展开，妖影短暂停顿后携毒飞出，抵达时吸魂层逆放。
/// 对照 TBiteSpiritPoisonous。
/// </remarks>
internal sealed class Skill21008(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10077, 10282);
        var spirit = Face(10280, 10279);
        Show(Cast.Caster, 0.6, spirit, 10309);
        var hit = Volley(0.63, spirit, 10309);
        Each(hit, 10369);
        React(hit, 0.6, Cast.Forward * 20, 8);
        return hit;
    }
}
