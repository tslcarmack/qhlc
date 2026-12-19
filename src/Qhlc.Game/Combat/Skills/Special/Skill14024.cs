namespace Qhlc.Game;

/// <summary>靈光乍現（14024）：每回合开始时随机抽取一个地、水、火、风四系伤害技能。</summary>
/// <remarks>
/// 本回合的威力、附加效果、目标上限、动作、图层和音效由抽中的技能决定。
/// 原技能编号用于分派，表现编号由 Battle.BeginInteractiveRound 选定。
/// </remarks>
internal sealed class Skill14024(SkillContext cast) : RandomSkillPlayback(cast);
