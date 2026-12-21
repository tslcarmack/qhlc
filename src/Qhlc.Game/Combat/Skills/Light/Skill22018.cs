namespace Qhlc.Game;

/// <summary>真‧烈焰之光（22018）：敌方最多 5 人，造成伤害并使目标眩晕。</summary>
/// <remarks>
/// 两次九百毫秒蓄势，按阵营选择两层弓影与三层箭雨，末格留在落点。
/// 对照 TLightFlames。声音调用：WB0011.WAV。
/// </remarks>
internal sealed class Skill22018(SkillContext cast) : ArrowDancePlayback(cast);
