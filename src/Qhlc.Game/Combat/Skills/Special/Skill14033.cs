namespace Qhlc.Game;

/// <summary>穿心瞬矢（14033）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移后拉弓，在目标处播放L10318、L10319、L10335等图层。
/// 原表现类：TCrossingBlinkArrow。音效：WA0076.wav。
/// </remarks>
internal sealed class Skill14033(SkillContext cast) : StripPlayback(cast);
