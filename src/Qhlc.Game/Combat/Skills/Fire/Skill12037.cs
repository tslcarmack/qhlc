namespace Qhlc.Game;

/// <summary>真．爵龍霸烈斬（12037）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 先出剑再推进，抵达后两次叠加刀光与爆裂，第二次使用尾段帧。
/// 对照 TNewDargonStrike。声音调用：WA0064.WAV。
/// </remarks>
internal sealed class Skill12037(SkillContext cast) : RendingSlashPlayback(cast);
