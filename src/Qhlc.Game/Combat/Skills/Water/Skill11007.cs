namespace Qhlc.Game;

/// <summary>治療術（11007）：友方单体，恢复生命值。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10070、L10128、L10004图层。
/// 原表现类：THeal。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill11007(SkillContext cast) : StripPlayback(cast);
