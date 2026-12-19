namespace Qhlc.Game;

/// <summary>真‧闇刃斬（23021）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者靠近目标后出击，在目标处播放L10817、L10818图层。
/// 原表现类：TDarkCut。音效：WA0065.wav。
/// </remarks>
internal sealed class Skill23021(SkillContext cast) : StripPlayback(cast);
