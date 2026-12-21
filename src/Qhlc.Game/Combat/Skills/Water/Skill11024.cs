namespace Qhlc.Game;

/// <summary>明鏡止水（11024）：友方单体，清除目标的负面状态。</summary>
/// <remarks>
/// 起手 500 毫秒后出现第一层光效，播完再切换第二层。
/// 原表现类：TBrightMirror。本地反馈声：WA0069.wav。
/// </remarks>
internal sealed class Skill11024(SkillContext cast) : TimedTargetPlayback(cast, 500, sealX: 6, targetY: -35, sequential: true);
