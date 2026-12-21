namespace Qhlc.Game;

/// <summary>集束光彈（22015）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 光弹两批升空，弧线回落后在各目标处爆开。
/// 对照 TCluster。声音调用：WA0072.WAV、WB0002.WAV。
/// </remarks>
internal sealed class Skill22015(SkillContext cast) : ConvergingVolleyPlayback(cast, 10916, 10917, 10918, 10919, 10920, 10921, 10922);
