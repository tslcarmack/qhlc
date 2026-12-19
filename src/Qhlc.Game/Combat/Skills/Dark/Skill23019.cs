namespace Qhlc.Game;

/// <summary>萬毒穿心（23019）：敌方最多 10 人，造成伤害并施加中毒。</summary>
/// <remarks>
/// 施法者前移至施法位，L10945沿直线飞向落点，在目标处播放L10937、L10938、L10939等图层。
/// 原表现类：TDarkFire。音效：WA0081.wav。
/// </remarks>
internal sealed class Skill23019(SkillContext cast) : StripPlayback(cast);
