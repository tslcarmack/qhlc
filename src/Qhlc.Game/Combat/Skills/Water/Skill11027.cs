namespace Qhlc.Game;

/// <summary>天迴冰舞（11027）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10070，L10518沿弧线飞向落点，在目标处播放L10019、L10150、L10100等图层。
/// 原表现类：TSkyFreezeStrike。音效：WA0072.wav。
/// </remarks>
internal sealed class Skill11027(SkillContext cast) : StripPlayback(cast);
