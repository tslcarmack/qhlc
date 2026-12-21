namespace Qhlc.Game;

/// <summary>闇黑連斬（23016）：敌方单体，连续结算两次伤害。</summary>
/// <remarks>
/// 先出剑再推进，抵达后两次叠加刀光与爆裂，第二次使用尾段帧。
/// 对照 TDarknessBehead。声音调用：WB0011.WAV。
/// </remarks>
internal sealed class Skill23016(SkillContext cast) : RendingSlashPlayback(cast);
