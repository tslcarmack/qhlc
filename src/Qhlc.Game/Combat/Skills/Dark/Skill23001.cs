namespace Qhlc.Game;

/// <summary>闇毒箭（23001）：敌方最多 3 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移后拉弓，在自身位置播放 L10800，L10798沿弧线飞向落点，在目标处播放L10801图层。
/// 原表现类：TFireArrow。音效：WB0008.wav、WB0006.wav。
/// </remarks>
internal sealed class Skill23001(SkillContext cast) : StripPlayback(cast);
