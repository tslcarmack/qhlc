namespace Qhlc.Game;

/// <summary>竹箭（20041）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10715图层。
/// 原表现类：TBambooWall。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20041(SkillContext cast) : StripPlayback(cast);
