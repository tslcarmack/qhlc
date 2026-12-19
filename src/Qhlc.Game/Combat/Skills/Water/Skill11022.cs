namespace Qhlc.Game;

/// <summary>冰魄錐（11022）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，L10287沿直线飞向落点，在目标处播放L10012、L10019、L10262等图层。
/// 原表现类：TFreezeVigor。音效：WA0072.wav。
/// </remarks>
internal sealed class Skill11022(SkillContext cast) : StripPlayback(cast);
