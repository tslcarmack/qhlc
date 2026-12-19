namespace Qhlc.Game;

/// <summary>驅象突（10023）：敌方最多 6 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10080图层。
/// 原表现类：TElephantsCrush。音效：WA0061.WAV。
/// </remarks>
internal sealed class Skill10023(SkillContext cast) : StripPlayback(cast);
