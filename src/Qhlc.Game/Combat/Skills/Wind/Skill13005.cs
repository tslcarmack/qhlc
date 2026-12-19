namespace Qhlc.Game;

/// <summary>隱身術（13005）：友方单体，使目标隐身并躲避攻击。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10077、L10003图层。
/// 原表现类：TLimpid。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill13005(SkillContext cast) : StripPlayback(cast);
