namespace Qhlc.Game;

/// <summary>滾石（10007）：敌方最多 2 人，造成伤害。</summary>
/// <remarks>
/// 滚石带着尘土沿选中纵列从前排滚向后排，穿过队列时结算。
/// 原表现类：TRollStone。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill10007(SkillContext cast) : StripPlayback(cast);
