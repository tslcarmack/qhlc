namespace Qhlc.Game;

/// <summary>凝氣護盾（14046）：友方单体，为目标施加护盾。</summary>
/// <remarks>
/// 护盾和对应阵营方向的外层光效同时出现，持续 800 毫秒。
/// 原表现类：TAngerShield。本地反馈声：WB0016.WAV。
/// </remarks>
internal sealed class Skill14046(SkillContext cast) : AngerShieldPlayback(cast);
