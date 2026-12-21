namespace Qhlc.Game;

/// <summary>風之戰意（13020）：友方单体，使目标加速。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10077，在目标处播放L10282图层。
/// 原表现类：TWindFaster。本地反馈声：WB0016.WAV。
/// </remarks>
internal sealed class Skill13020(SkillContext cast) : TimedTargetPlayback(cast, 800, 1000, sealX: 6);
