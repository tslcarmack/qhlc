namespace Qhlc.Game;

/// <summary>人亡送葬火（21022）：敌方最多 2 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10733图层。
/// 原表现类：TYellowScarfAnger。音效：WA0080.wav。
/// </remarks>
internal sealed class Skill21022(SkillContext cast) : StripPlayback(cast);
