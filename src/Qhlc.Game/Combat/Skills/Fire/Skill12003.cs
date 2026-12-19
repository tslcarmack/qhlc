namespace Qhlc.Game;

/// <summary>火箭（12003）：敌方最多 3 人，造成伤害。</summary>
/// <remarks>
/// 拉弓后按目标方向发射火箭，箭矢沿弧线飞行，在各自落点爆开。
/// 原表现类：TFireArrow。音效：WB0008.wav、WB0006.wav。
/// </remarks>
internal sealed class Skill12003(SkillContext cast) : StripPlayback(cast);
