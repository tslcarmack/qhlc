namespace Qhlc.Game;

/// <summary>四人施毒（20023）：敌方最多 4 人，使目标中毒，持续损失生命值。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10049图层。
/// 原表现类：TTurtlePoison。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20023(SkillContext cast) : StripPlayback(cast);
