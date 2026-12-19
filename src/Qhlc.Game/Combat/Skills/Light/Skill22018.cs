namespace Qhlc.Game;

/// <summary>真‧烈焰之光（22018）：敌方最多 5 人，造成伤害并使目标眩晕。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10848、L10849、L10850等图层。图层时序为估算值。
/// 原表现类：TLightFlames。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill22018(SkillContext cast) : StripPlayback(cast);
