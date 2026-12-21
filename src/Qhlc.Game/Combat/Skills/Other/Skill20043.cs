using Godot;

namespace Qhlc.Game;

/// <summary>巨石（20043）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 起尘后巨石与烟尘同步推进，落点响两次，结算一次。
/// 对照 TBigRollStone。声音调用：WB0011.WAV。
/// </remarks>
internal sealed class Skill20043(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10016);
        var hit = Volley(0.8, Face(10723, 10724), 10016);
        ImpactSounds.Add(hit + 0.15);
        React(hit, 0.7, Cast.Forward * 48, 22, true);
        return hit;
    }
}
