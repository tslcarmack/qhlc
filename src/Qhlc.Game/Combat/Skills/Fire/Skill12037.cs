namespace Qhlc.Game;

/// <summary>真．爵龍霸烈斬（12037）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者靠近目标后出击，在目标处播放L10791、L10792、L10790等图层。图层时序为估算值。
/// 原表现类：TNewDargonStrike。音效：WA0064.wav。
/// </remarks>
internal sealed class Skill12037(SkillContext cast) : StripPlayback(cast);
