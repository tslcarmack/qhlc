namespace Qhlc.Game;

/// <summary>投石巨車（20037）：敌方最多 6 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，L10703沿弧线飞向落点，在目标处播放L10121、L10466、L10000图层。
/// 原表现类：TBigThrowCar。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20037(SkillContext cast) : StripPlayback(cast);
