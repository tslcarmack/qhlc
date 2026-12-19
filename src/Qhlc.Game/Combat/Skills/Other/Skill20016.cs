namespace Qhlc.Game;

/// <summary>龍頭（20016）：敌方最多 3 人，使目标眩晕，暂时无法行动。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10000图层。
/// 原表现类：TDragonHead。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20016(SkillContext cast) : StripPlayback(cast);
