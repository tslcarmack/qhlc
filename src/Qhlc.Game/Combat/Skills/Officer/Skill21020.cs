namespace Qhlc.Game;

/// <summary>天誅太平咒（21020）：敌方最多 3 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，L10738沿直线飞向落点，在目标处播放L10731图层。
/// 原表现类：TDarkIncantation。音效：WB0003.WAV。
/// </remarks>
internal sealed class Skill21020(SkillContext cast) : StripPlayback(cast);
