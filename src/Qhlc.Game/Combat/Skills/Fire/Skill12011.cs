namespace Qhlc.Game;

/// <summary>八面火輪（12011）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10064、L10126、L10098等图层。
/// 原表现类：TEightFire。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill12011(SkillContext cast) : StripPlayback(cast);
