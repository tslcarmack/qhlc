namespace Qhlc.Game;

/// <summary>狂風（13004）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10077，L10138沿直线飞向落点，在目标处播放L10136图层。
/// 原表现类：TCrazyWind。音效：WA0059.WAV、WB0011.wav。
/// </remarks>
internal sealed class Skill13004(SkillContext cast) : WindProjectilePlayback(cast);
