namespace Qhlc.Game;

/// <summary>清流（11004）：友方单体，同时恢复生命值和 SP。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10070、L10022、L10025等图层。
/// 原表现类：TPureRiver。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill11004(SkillContext cast) : StripPlayback(cast);
