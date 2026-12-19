namespace Qhlc.Game;

/// <summary>霸意（14040）：友方单体，为目标施加会心状态。</summary>
/// <remarks>
/// 施法者前移至施法位，L10011沿直线飞向落点，在目标处播放L10436、L10283图层。
/// 原表现类：TAngryMind。音效：WA0069.wav。
/// </remarks>
internal sealed class Skill14040(SkillContext cast) : StripPlayback(cast);
