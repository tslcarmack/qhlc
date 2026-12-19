namespace Qhlc.Game;

/// <summary>無間震波（10027）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10080，L10063沿直线飞向落点，在目标处播放L10363、L10147、L10439等图层。
/// 原表现类：TWeightlessWave。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill10027(SkillContext cast) : StripPlayback(cast);
