namespace Qhlc.Game;

/// <summary>混亂（14021）：敌方单体，施加混乱，阻止目标正常行动。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10079，在目标处播放L10020图层。
/// 原表现类：TChaos。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill14021(SkillContext cast) : TimedTargetPlayback(cast, 800, 1000, sealX: 5);
