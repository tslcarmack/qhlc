namespace Qhlc.Game;

/// <summary>強弓井欄（20038）：敌方最多 5 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移后拉弓，在目标处播放L10053、L10054、L10466图层。图层时序为估算值。
/// 原表现类：TStrongArrowTower。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20038(SkillContext cast) : StripPlayback(cast);
