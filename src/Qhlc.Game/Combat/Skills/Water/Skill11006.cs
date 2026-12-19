namespace Qhlc.Game;

/// <summary>回魔術（11006）：友方单体，恢复 SP。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10070、L10022、L10035图层。
/// 原表现类：TAddSp。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill11006(SkillContext cast) : StripPlayback(cast);
