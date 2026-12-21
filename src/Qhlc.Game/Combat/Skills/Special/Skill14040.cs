namespace Qhlc.Game;

/// <summary>霸意（14040）：友方单体，为目标施加会心状态。</summary>
/// <remarks>
/// 第四帧放出两道主光和两道侧光，抵达时加持，八百毫秒后收声。
/// 对照 TAngryMind。声音调用：WA0069.WAV。
/// </remarks>
internal sealed class Skill14040(SkillContext cast) : FocusVolleyPlayback(cast);
