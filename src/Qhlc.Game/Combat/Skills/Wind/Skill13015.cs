namespace Qhlc.Game;

/// <summary>青龍（13015）：敌方最多 3 人，造成伤害。</summary>
/// <remarks>
/// 青龙按阵营方向分段显形，龙身与龙尾依次推进，击中时将目标挑起。
/// 原表现类：TDragon3。音效：WA0065.wav、WA0059.WAV。
/// </remarks>
internal sealed class Skill13015(SkillContext cast) : DragonPlayback(cast);
