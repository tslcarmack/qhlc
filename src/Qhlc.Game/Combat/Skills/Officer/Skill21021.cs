namespace Qhlc.Game;

/// <summary>地滅驚濤陣（21021）：敌方最多 6 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10732、L10736图层。
/// 原表现类：TYellowScarfViolentWave。音效：WA0072.wav。
/// </remarks>
internal sealed class Skill21021(SkillContext cast) : StripPlayback(cast);
