namespace Qhlc.Game;

/// <summary>箭神‧定軍（21019）：敌方最多 2 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移后拉弓，L10727沿直线飞向落点，在目标处播放L10729、L10730、L10096图层。
/// 原表现类：TBigBow。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill21019(SkillContext cast) : StripPlayback(cast);
