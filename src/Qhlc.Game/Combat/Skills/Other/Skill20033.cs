namespace Qhlc.Game;

/// <summary>絕望之劍（20033）：敌方最多 2 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10706、L10707图层。
/// 原表现类：TSwordBreath。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20033(SkillContext cast) : StripPlayback(cast);
