namespace Qhlc.Game;

/// <summary>四人混亂（20014）：敌方最多 4 人，施加混乱，阻止目标正常行动。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10079，在目标处播放L10020图层。
/// 原表现类：TChaos4。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20014(SkillContext cast) : TimedTargetPlayback(cast, 800, 1000, sealX: 5);
