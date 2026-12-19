namespace Qhlc.Game;

/// <summary>九尾狐魅惑（20051）：敌方最多 5 人，施加混乱，阻止目标正常行动。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10952、L10953图层。
/// 原表现类：TSkill_20051。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20051(SkillContext cast) : StripPlayback(cast);
