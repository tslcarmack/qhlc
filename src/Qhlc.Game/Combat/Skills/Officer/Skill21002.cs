namespace Qhlc.Game;

/// <summary>寒冰貫（21002）：敌方最多 5 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10070，L10337沿直线飞向落点，在目标处播放L10083、L10019、L10273等图层。
/// 原表现类：TColdAdularia。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill21002(SkillContext cast) : StripPlayback(cast);
