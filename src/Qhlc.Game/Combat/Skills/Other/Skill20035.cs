namespace Qhlc.Game;

/// <summary>精鋼刀車（20035）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10000图层。
/// 原表现类：TSteelKnifeCar。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20035(SkillContext cast) : StripPlayback(cast);
