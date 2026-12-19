namespace Qhlc.Game;

/// <summary>連弩車（20036）：敌方最多 6 人，连续结算两次伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，L10072沿弧线飞向落点，在目标处播放L10000图层。
/// 原表现类：TRepeatBoltCar。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20036(SkillContext cast) : StripPlayback(cast);
