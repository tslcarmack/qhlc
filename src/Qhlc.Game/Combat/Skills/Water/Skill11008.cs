namespace Qhlc.Game;

/// <summary>洪水（11008）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10070，在目标处播放L10071图层。
/// 原表现类：TFloodWater。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill11008(SkillContext cast) : StripPlayback(cast);
