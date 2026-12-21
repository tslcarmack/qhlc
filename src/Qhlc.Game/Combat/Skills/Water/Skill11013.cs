namespace Qhlc.Game;

/// <summary>復活術（11013）：友方单体，复活倒地的队友，恢复约三分之一的最大生命值。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10070，在目标处播放L10141图层。
/// 原表现类：TRevive。本地反馈声：WA0070.wav。
/// </remarks>
internal sealed class Skill11013(SkillContext cast) : TimedTargetPlayback(cast, 800, sealX: 6);
