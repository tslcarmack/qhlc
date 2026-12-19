namespace Qhlc.Game;

/// <summary>炸藥（20042）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10717、L10104图层。
/// 原表现类：TBrickWall。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20042(SkillContext cast) : StripPlayback(cast);
