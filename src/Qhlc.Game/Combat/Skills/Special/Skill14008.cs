namespace Qhlc.Game;

/// <summary>昏睡（14008）：敌方单体，使目标昏睡，限制行动并持续扣血。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10079，在目标处播放L10059、L10016图层。
/// 原表现类：TTrance。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill14008(SkillContext cast) : TrancePlayback(cast);
