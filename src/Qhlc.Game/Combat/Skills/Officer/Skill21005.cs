namespace Qhlc.Game;

/// <summary>猛牛襲（21005）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者靠近目标后出击，L10024沿直线飞向落点，在目标处播放L10010、L10388、L10389等图层。
/// 原表现类：TViolentCattle。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill21005(SkillContext cast) : StripPlayback(cast);
