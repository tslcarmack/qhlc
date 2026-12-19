namespace Qhlc.Game;

/// <summary>袖裡劍（23005）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10870、L10872、L10874等图层。
/// 原表现类：TSwordSleeve。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill23005(SkillContext cast) : StripPlayback(cast);
