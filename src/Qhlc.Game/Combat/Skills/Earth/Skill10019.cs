namespace Qhlc.Game;

/// <summary>招喚大岩（10019）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 连续砸地三次，首击结算伤害并逐目标判定眩晕。仅眩晕者头顶持续显示星环。
/// 原表现类：TRocky1。音效：WA0066.wav。
/// </remarks>
internal sealed class Skill10019(SkillContext cast) : RockyPlayback(cast);
