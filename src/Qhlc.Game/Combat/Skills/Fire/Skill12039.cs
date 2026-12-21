namespace Qhlc.Game;

/// <summary>大聖斬妖奧義（12039）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 先出剑再推进，抵达后两次叠加刀光与爆裂，第二次使用尾段帧。
/// 对照 TSkill_12038。声音调用：WB0011.WAV。
/// </remarks>
internal sealed class Skill12039(SkillContext cast) : RendingSlashPlayback(cast);
