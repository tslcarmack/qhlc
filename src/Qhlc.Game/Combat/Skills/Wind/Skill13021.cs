namespace Qhlc.Game;

/// <summary>斗轉星移（13021）：友方单体，使目标能够反弹受到的攻击伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10077，在目标处播放L10266图层。
/// 原表现类：TTransferAttack。本地反馈声：WB0016.WAV。
/// </remarks>
internal sealed class Skill13021(SkillContext cast) : TimedTargetPlayback(cast, 800, sealX: 5, targetX: 5);
