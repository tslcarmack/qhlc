namespace Qhlc.Game;

/// <summary>炙燄怒（21007）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，L10353沿直线飞向落点，在目标处播放L10352、L10028图层。
/// 原表现类：TRoastFlame。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill21007(SkillContext cast) : StripPlayback(cast);
