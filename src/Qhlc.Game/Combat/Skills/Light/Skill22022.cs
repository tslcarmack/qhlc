namespace Qhlc.Game;

/// <summary>權傾萬里（22022）：敌方最多 6 人，束缚目标，限制行动。</summary>
/// <remarks>
/// 两次九百毫秒蓄势，按阵营选择两层弓影与三层箭雨，末格留在落点。
/// 对照 TSkill22022。声音调用：WB0011.WAV。
/// </remarks>
internal sealed class Skill22022(SkillContext cast) : ArrowDancePlayback(cast);
