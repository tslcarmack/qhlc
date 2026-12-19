namespace Qhlc.Game;

/// <summary>真‧瞳光之絆（22017）：敌方单体，造成伤害并束缚目标。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10927、L10928、L10929等图层。图层时序为估算值。
/// 原表现类：TSightCaptivity。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill22017(SkillContext cast) : StripPlayback(cast);
