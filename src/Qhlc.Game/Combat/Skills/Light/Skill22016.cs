namespace Qhlc.Game;

/// <summary>瞳光之絆（22016）：敌方单体，造成伤害并束缚目标。</summary>
/// <remarks>
/// 双层光效展开 300 毫秒后进入蓄力，第 12 帧触发命中。
/// 对照 TSightCaptivity。声音调用：WB0011.WAV。
/// </remarks>
internal sealed class Skill22016(SkillContext cast) : FrostPunchPlayback(cast);
