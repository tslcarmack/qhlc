namespace Qhlc.Game;

/// <summary>袖裡劍（23005）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 蓄势七百毫秒，按朝向选出击图，八百毫秒后留箭，最后回收。
/// 对照 TSwordSleeve。声音调用：WB0011.WAV。
/// </remarks>
internal sealed class Skill23005(SkillContext cast) : BlinkArrowPlayback(cast);
