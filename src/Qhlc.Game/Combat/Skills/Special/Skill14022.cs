namespace Qhlc.Game;

/// <summary>解混亂（14022）：友方单体，解除混乱。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10079，在目标处播放L10022、L10028图层。
/// 原表现类：TDisChaos。本地反馈声：WA0069.wav。
/// </remarks>
internal sealed class Skill14022(SkillContext cast) : TimedTargetPlayback(cast, 800, sealX: 5, targetY: -35);
