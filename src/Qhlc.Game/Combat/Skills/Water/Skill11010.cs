namespace Qhlc.Game;

/// <summary>全治療術（11010）：友方最多 10 人，恢复生命值。</summary>
/// <remarks>
/// 水系法阵起手 800 毫秒后，每名目标同时出现两层治疗效果。
/// 原表现类：TAllHeal。本地反馈声：WA0070.wav。
/// </remarks>
internal sealed class Skill11010(SkillContext cast) : TimedTargetPlayback(cast, 800, sealX: 6);
