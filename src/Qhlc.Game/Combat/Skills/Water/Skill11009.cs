namespace Qhlc.Game;

/// <summary>全回魔術（11009）：友方最多 10 人，恢复 SP。</summary>
/// <remarks>
/// 水系法阵起手 800 毫秒后，每名目标同时出现两层回魔效果。
/// 原表现类：TAllAddSp。本地反馈声：WA0070.wav。
/// </remarks>
internal sealed class Skill11009(SkillContext cast) : TimedTargetPlayback(cast, 800, sealX: 6);
