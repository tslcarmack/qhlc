namespace Qhlc.Game;

/// <summary>霜雷拳（11028）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 双层光效展开 300 毫秒后进入蓄力，第 12 帧触发命中。
/// 对照 TFreezePunch。声音调用：WA0060.WAV、WA0072.WAV。
/// </remarks>
internal sealed class Skill11028(SkillContext cast) : FrostPunchPlayback(cast);
