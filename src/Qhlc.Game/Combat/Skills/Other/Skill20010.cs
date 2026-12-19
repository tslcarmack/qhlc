namespace Qhlc.Game;

/// <summary>刀車（20010）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10000、L10040图层。
/// 原表现类：TKnifeCar。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20010(SkillContext cast) : StripPlayback(cast);
