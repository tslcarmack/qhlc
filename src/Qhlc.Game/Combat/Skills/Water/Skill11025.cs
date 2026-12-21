namespace Qhlc.Game;

/// <summary>進階狀解（11025）：友方最多 3 人，清除目标的负面状态。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10070，在目标处播放L10094图层。
/// 原表现类：TStatusRelease。本地反馈声：WA0069.wav。
/// </remarks>
internal sealed class Skill11025(SkillContext cast) : TimedTargetPlayback(cast, 1000, sealX: 7);
