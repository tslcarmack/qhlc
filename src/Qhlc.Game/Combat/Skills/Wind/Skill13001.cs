namespace Qhlc.Game;

/// <summary>御風術（13001）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10077，L10017沿直线飞向落点。
/// 原表现类：TDriveWind。音效：WA0059.WAV、WB0011.wav。
/// </remarks>
internal sealed class Skill13001(SkillContext cast) : WindProjectilePlayback(cast);
