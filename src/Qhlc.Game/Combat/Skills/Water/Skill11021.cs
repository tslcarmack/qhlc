namespace Qhlc.Game;

/// <summary>冰旋斬（11021）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10070，在目标处播放L10307、L10306图层。
/// 原表现类：TIceCircularSaw。音效：WA0072.wav。
/// </remarks>
internal sealed class Skill11021(SkillContext cast) : StripPlayback(cast);
