namespace Qhlc.Game;

/// <summary>怒濤戰踏（14042）：敌方最多 3 人，造成伤害并使目标眩晕。</summary>
/// <remarks>
/// 双向冲锋先聚集三道残影，再分出两束侧刃，接触时同时展开三层击打。
/// 对照 TWarStep。声音调用：WA0066.WAV。
/// </remarks>
internal sealed class Skill14042(SkillContext cast) : TridentRushPlayback(cast);
