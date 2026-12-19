namespace Qhlc.Game;

/// <summary>刀劍深淵（21017）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10103、L10675、L10250等图层。
/// 原表现类：TSwordHell。音效：WB0020.WAV。
/// </remarks>
internal sealed class Skill21017(SkillContext cast) : StripPlayback(cast);
