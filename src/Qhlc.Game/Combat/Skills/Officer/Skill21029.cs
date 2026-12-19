namespace Qhlc.Game;

/// <summary>洛水凝息（21029）：敌方最多 6 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10344、L10742、L10301等图层。图层时序为估算值。
/// 原表现类：TMagicSwordWater。音效：WB0023.wav。
/// </remarks>
internal sealed class Skill21029(SkillContext cast) : StripPlayback(cast);
