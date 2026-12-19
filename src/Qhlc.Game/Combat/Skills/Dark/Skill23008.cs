namespace Qhlc.Game;

/// <summary>妖術激化（23008）：友方最多 5 人，为目标施加会心状态。</summary>
/// <remarks>
/// 施法者前移至施法位，L10808沿直线飞向落点，在目标处播放L10807、L10811图层。
/// 原表现类：TWitchcraft。音效：WA0069.wav。
/// </remarks>
internal sealed class Skill23008(SkillContext cast) : StripPlayback(cast);
