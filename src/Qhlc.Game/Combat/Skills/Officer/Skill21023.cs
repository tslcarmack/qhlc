namespace Qhlc.Game;

/// <summary>蒼天已死黃天當立（21023）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10731、L10732、L10733等图层。
/// 原表现类：THeavenDeadYellowSupersed。音效：WA0080.wav。
/// </remarks>
internal sealed class Skill21023(SkillContext cast) : StripPlayback(cast);
