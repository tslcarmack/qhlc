namespace Qhlc.Game;

/// <summary>箭舞九天（14037）：敌方最多 6 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移后拉弓，在目标处播放L10283、L10321、L10322等图层。图层时序为估算值。
/// 原表现类：TArrowOverSky。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill14037(SkillContext cast) : StripPlayback(cast);
