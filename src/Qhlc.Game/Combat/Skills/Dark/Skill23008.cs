namespace Qhlc.Game;

/// <summary>妖術激化（23008）：友方最多 5 人，为目标施加会心状态。</summary>
/// <remarks>
/// 第四帧放出两道主光和两道侧光，抵达时加持，八百毫秒后收声。
/// 对照 TWitchcraft。声音调用：WA0069.WAV。
/// </remarks>
internal sealed class Skill23008(SkillContext cast) : FocusVolleyPlayback(cast);
