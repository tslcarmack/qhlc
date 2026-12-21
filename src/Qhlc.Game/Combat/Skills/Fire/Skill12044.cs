namespace Qhlc.Game;

/// <summary>白虎藏地噬奧義（12044）：敌方最多 5 人，造成伤害。</summary>
/// <remarks>
/// 蓄势八百毫秒，主冲击和地裂同时出现，三百毫秒后地裂再现，两声间隔八百毫秒。
/// 对照 TSkill_12043。声音调用：WB0011.WAV。
/// </remarks>
internal sealed class Skill12044(SkillContext cast) : DoubleBurstPlayback(cast);
