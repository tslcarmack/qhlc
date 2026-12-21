namespace Qhlc.Game;

/// <summary>冰旋斬（11021）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 冰刃分裂后集中切向目标，碎冰与第二声斩击同时出现。
/// 对照 TIceCircularSaw。声音调用：WA0072.WAV、WB0002.WAV。
/// </remarks>
internal sealed class Skill11021(SkillContext cast) : SplitDiscPlayback(cast, 10070, 10307, 10306, 10286);
