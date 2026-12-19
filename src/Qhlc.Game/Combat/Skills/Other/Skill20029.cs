namespace Qhlc.Game;

/// <summary>白虎粒子砲（20029）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 先连续两次蓄力，炮口亮起后射出光束，300 毫秒后各目标出现命中光效。
/// 原表现类：TTigerCast。音效：WA0069.wav、WA0064.wav、WB0023.wav。
/// </remarks>
internal sealed class Skill20029(SkillContext cast) : TigerCastPlayback(cast);
