namespace Qhlc.Game;

/// <summary>真‧闇刃斬（23021）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 暗刃起手一百毫秒后转为弧线飞行，接触时展开斩击层。
/// 对照 TDarkCut。声音调用：WA0065.WAV。
/// </remarks>
internal sealed class Skill23021(SkillContext cast) : DarkBladePlayback(cast);
