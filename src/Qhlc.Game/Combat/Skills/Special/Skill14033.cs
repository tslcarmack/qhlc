namespace Qhlc.Game;

/// <summary>穿心瞬矢（14033）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 蓄势七百毫秒，按朝向选出击图，八百毫秒后留箭，最后回收。
/// 对照 TCrossingBlinkArrow。声音调用：WA0078.WAV、WA0076.WAV。
/// </remarks>
internal sealed class Skill14033(SkillContext cast) : BlinkArrowPlayback(cast);
