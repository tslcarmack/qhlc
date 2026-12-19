namespace Qhlc.Game;

/// <summary>光矛術（22001）：敌方最多 3 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移后拉弓，在自身位置播放 L10796，L10794沿弧线飞向落点，在目标处播放L10797图层。
/// 原表现类：TFireArrow。音效：WB0008.wav、WB0006.wav。
/// </remarks>
internal sealed class Skill22001(SkillContext cast) : StripPlayback(cast);
