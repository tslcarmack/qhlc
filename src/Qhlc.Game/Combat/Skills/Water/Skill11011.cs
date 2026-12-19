namespace Qhlc.Game;

/// <summary>冰雹（11011）：敌方最多 5 人，造成伤害。</summary>
/// <remarks>
/// 分两轮落下冰雹，每轮五个落点，各自生成碎冰和尘雾。
/// 原表现类：THailStone。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill11011(SkillContext cast) : StripPlayback(cast);
