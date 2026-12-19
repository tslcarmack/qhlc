namespace Qhlc.Game;

/// <summary>無形無相（13025）：友方单体，使目标隐身并躲避攻击。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10077，在目标处播放L10298图层。
/// 原表现类：TInvisible。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill13025(SkillContext cast) : StripPlayback(cast);
