namespace Qhlc.Game;

/// <summary>真‧迷惑毒針（23022）：敌方最多 3 人，造成伤害并使目标混乱。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10859、L10860、L10861等图层。图层时序为估算值。
/// 原表现类：TLethal。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill23022(SkillContext cast) : StripPlayback(cast);
