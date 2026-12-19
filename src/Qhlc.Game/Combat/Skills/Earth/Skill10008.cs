namespace Qhlc.Game;

/// <summary>飛砂走石（10008）：敌方最多 5 人，造成伤害。</summary>
/// <remarks>
/// 分两轮投出砂石，每轮五发，第一轮全部落地后才开始第二轮。
/// 原表现类：TFlySand。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill10008(SkillContext cast) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        // 落点逐发发声，第一轮主石命中时只结算一次。
        PlayImpactSound = false;
        return Cast.Player.PlayVolleys(Cast.Program.Spawns, Cast.Caster, Cast.Primary, Cast.Team, ImpactSounds);
    }
}
