namespace Qhlc.Game;

/// <summary>真‧佛光掌（22020）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 双层光效展开 300 毫秒后进入蓄力，第 12 帧触发命中。
/// 对照 TLightHand。声音调用：WB0011.WAV。
/// </remarks>
internal sealed class Skill22020(SkillContext cast) : FrostPunchPlayback(cast);
