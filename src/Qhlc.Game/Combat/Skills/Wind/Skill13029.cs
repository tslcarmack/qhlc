namespace Qhlc.Game;

/// <summary>山嵐（13029）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 两侧刀光同时展开，五十和一百五十毫秒处追加斩击，最后飞向落点。
/// 对照 TMountainThrow。声音调用：WB0021.WAV。
/// </remarks>
internal sealed class Skill13029(SkillContext cast) : CrossCutPlayback(cast);
