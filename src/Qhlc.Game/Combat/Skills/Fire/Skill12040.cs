namespace Qhlc.Game;

/// <summary>金晴火眼（12040）：敌方最多 3 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移后拉弓，在自身位置播放 L10950，L10948沿弧线飞向落点，在目标处播放L10951图层。
/// 原表现类：TFireArrow。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill12040(SkillContext cast) : StripPlayback(cast);
