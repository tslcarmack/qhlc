namespace Qhlc.Game;

/// <summary>閃躲（13003）：友方单体，使目标有机会闪避攻击。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10077、L10137图层。
/// 原表现类：TAvoid。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill13003(SkillContext cast) : StripPlayback(cast);
