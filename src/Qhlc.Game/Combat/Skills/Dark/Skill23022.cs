namespace Qhlc.Game;

/// <summary>真‧迷惑毒針（23022）：敌方最多 3 人，造成伤害并使目标混乱。</summary>
/// <remarks>
/// 两次九百毫秒蓄势，按阵营选择两层弓影与三层箭雨，末格留在落点。
/// 对照 TLethal。声音调用：WB0011.WAV。
/// </remarks>
internal sealed class Skill23022(SkillContext cast) : ArrowDancePlayback(cast);
