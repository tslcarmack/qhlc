namespace Qhlc.Game;

/// <summary>湧泉（11005）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10046图层。
/// 原表现类：TFountain。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill11005(SkillContext cast) : StripPlayback(cast);
