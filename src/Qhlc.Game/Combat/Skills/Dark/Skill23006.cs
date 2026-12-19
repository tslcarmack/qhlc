namespace Qhlc.Game;

/// <summary>骷髏投擲（23006）：敌方最多 4 人，造成伤害。</summary>
/// <remarks>
/// 向五个落点分两轮投掷骷髅，每轮落地时播放碎片和尘雾。
/// 原表现类：TThrowSkull。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill23006(SkillContext cast) : StripPlayback(cast);
