namespace Qhlc.Game;

/// <summary>施毒（14015）：敌方单体，使目标中毒，持续损失生命值。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10079，在目标处播放L10049图层。
/// 原表现类：TPoision。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill14015(SkillContext cast) : PoisonPlayback(cast);
