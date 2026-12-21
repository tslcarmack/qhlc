namespace Qhlc.Game;

/// <summary>暈斬（23015）：敌方单体，造成伤害并使目标眩晕。</summary>
/// <remarks>
/// 两侧刀光同时展开，五十和一百五十毫秒处追加斩击，最后飞向落点。
/// 对照 TDizzyCut。声音调用：WB0021.WAV。
/// </remarks>
internal sealed class Skill23015(SkillContext cast) : CrossCutPlayback(cast);
