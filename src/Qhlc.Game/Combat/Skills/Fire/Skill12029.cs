namespace Qhlc.Game;

/// <summary>赤龍炬（12029）：敌方最多 5 人，造成伤害。</summary>
/// <remarks>
/// 蓄势八百毫秒，主冲击和地裂同时出现，三百毫秒后地裂再现，两声间隔八百毫秒。
/// 对照 TFireTwister。声音调用：WA0080.WAV。
/// </remarks>
internal sealed class Skill12029(SkillContext cast) : DoubleBurstPlayback(cast);
