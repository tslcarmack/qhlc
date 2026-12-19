namespace Qhlc.Game;

/// <summary>巫毒娃娃（23007）：敌方单体，施加混乱，阻止目标正常行动。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10846，在目标处播放L10847图层。
/// 原表现类：TVoodooDoll。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill23007(SkillContext cast) : TimedTargetPlayback(cast, 800, 1000);
