namespace Qhlc.Game;

/// <summary>六迴天冰舞（11034）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10070，L10521沿直线飞向落点，在目标处播放L10409、L10289图层。
/// 原表现类：TSkyIceStrike。音效：WA0072.wav。
/// </remarks>
internal sealed class Skill11034(SkillContext cast) : StripPlayback(cast);
