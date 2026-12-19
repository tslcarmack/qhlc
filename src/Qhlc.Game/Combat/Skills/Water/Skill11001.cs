namespace Qhlc.Game;

/// <summary>水淹術（11001）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10070、L10048图层。
/// 原表现类：TFlood。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill11001(SkillContext cast) : StripPlayback(cast);
