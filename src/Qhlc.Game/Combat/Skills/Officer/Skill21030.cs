namespace Qhlc.Game;

/// <summary>岩葉飄劍破（21030）：敌方最多 6 人，造成伤害。</summary>
/// <remarks>
/// 法阵起手后剑光分三段推进，第二段前停顿四百毫秒，最终在各目标处爆开。
/// 对照 TMagicSwordEarth。声音调用：WA0073.WAV、WB0023.WAV。
/// </remarks>
internal sealed class Skill21030(SkillContext cast) : SpiritSwordPlayback(cast);
