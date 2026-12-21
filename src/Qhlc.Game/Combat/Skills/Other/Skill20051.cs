namespace Qhlc.Game;

/// <summary>九尾狐魅惑（20051）：敌方最多 5 人，施加混乱，阻止目标正常行动。</summary>
/// <remarks>
/// 前八百毫秒在施法者处展开魅影，目标魅惑层保留一秒。
/// 对照 TSkill_20051。
/// </remarks>
internal sealed class Skill20051(SkillContext cast) : TimedTargetPlayback(cast, 800, 1000);
