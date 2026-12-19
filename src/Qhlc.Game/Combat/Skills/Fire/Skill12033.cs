namespace Qhlc.Game;

/// <summary>爵龍霸烈斬（12033）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者靠近目标后出击，在目标处播放L10515、L10516、L10440等图层。图层时序为估算值。
/// 原表现类：TDargonStrike。音效：WA0064.wav。
/// </remarks>
internal sealed class Skill12033(SkillContext cast) : StripPlayback(cast);
