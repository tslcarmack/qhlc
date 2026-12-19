namespace Qhlc.Game;

/// <summary>衰神（20004）：敌方单体，弱化目标并缩小其身形。</summary>
/// <remarks>
/// 施法者前移至施法位，L10151沿直线飞向落点，在目标处播放L10082图层。
/// 原表现类：TPoor。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20004(SkillContext cast) : StripPlayback(cast);
