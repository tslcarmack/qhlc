namespace Qhlc.Game;

/// <summary>召喚中玄武（23013）：敌方最多 6 人，造成伤害。</summary>
/// <remarks>
/// 玄武蓄力后展开大范围水幕，目标位置出现冲击效果，召唤主体随后淡出。
/// 原表现类：TBasaltic2。音效：WE0003.wav、WE0004.wav。
/// </remarks>
internal sealed class Skill23013(SkillContext cast) : TidePlayback(cast);
