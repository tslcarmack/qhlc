using Godot;

namespace Qhlc.Game;

/// <summary>衰神（20004）：敌方单体，弱化目标并缩小其身形。</summary>
/// <remarks>
/// 施法者处起阵，八百毫秒后飞向各目标，飞抵时生效。
/// 对照 TPoor。声音调用：WB0011.WAV。
/// </remarks>
internal sealed class Skill20004(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10082);
        return Volley(0.8, 10151);
    }
}
