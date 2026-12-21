namespace Qhlc.Game;

/// <summary>蛇矛魂噬擊奧義（12042）：敌方最多 3 人，造成伤害。</summary>
/// <remarks>
/// 双向冲锋先聚集三道残影，再分出两束侧刃，接触时同时展开三层击打。
/// 对照 TSkill_12041。声音调用：WA0066.WAV。
/// </remarks>
internal sealed class Skill12042(SkillContext cast) : TridentRushPlayback(cast);
