namespace Qhlc.Game;

/// <summary>箭舞九天（14037）：敌方最多 6 人，造成伤害。</summary>
/// <remarks>
/// 两次九百毫秒蓄势，按阵营选择两层弓影与三层箭雨，末格留在落点。
/// 对照 TArrowOverSky。声音调用：WB0011.WAV。
/// </remarks>
internal sealed class Skill14037(SkillContext cast) : ArrowDancePlayback(cast);
