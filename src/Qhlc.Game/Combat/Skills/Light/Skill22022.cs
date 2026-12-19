namespace Qhlc.Game;

/// <summary>權傾萬里（22022）：敌方最多 6 人，束缚目标，限制行动。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10983、L10984、L10985等图层。图层时序为估算值。
/// 原表现类：TSkill22022。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill22022(SkillContext cast) : StripPlayback(cast);
