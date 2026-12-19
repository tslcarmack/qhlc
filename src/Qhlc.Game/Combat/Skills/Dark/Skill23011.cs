namespace Qhlc.Game;

/// <summary>玄武（23011）：敌方最多 3 人，造成伤害。</summary>
/// <remarks>
/// 玄武蓄力后展开大范围水幕，目标位置出现冲击效果，召唤主体随后淡出。
/// 原表现类：TBasaltic3。音效：WE0003.wav、WE0004.wav。
/// </remarks>
internal sealed class Skill23011(SkillContext cast) : TidePlayback(cast);
