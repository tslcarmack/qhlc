namespace Qhlc.Game;

/// <summary>風動痕（21016）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10417、L10644、L10653等图层。
/// 原表现类：TWindMove。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill21016(SkillContext cast) : StripPlayback(cast);
