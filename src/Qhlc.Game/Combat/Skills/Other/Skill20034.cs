namespace Qhlc.Game;

/// <summary>牛頭衝車（20034）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，L10705沿直线飞向落点，在目标处播放L10289、L10000、L10019图层。
/// 原表现类：TCowDashCar。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20034(SkillContext cast) : StripPlayback(cast);
