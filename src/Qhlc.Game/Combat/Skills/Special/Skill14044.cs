namespace Qhlc.Game;

/// <summary>天降神盾（14044）：友方单体，为目标施加护盾。</summary>
/// <remarks>
/// 护盾先直落再切换抛物线，落地定在第十二帧并同步展开脚下两层光效。
/// 对照 TMagicalShield。本地反馈声：WB0016.WAV。
/// </remarks>
internal sealed class Skill14044(SkillContext cast) : DescendingShieldPlayback(cast);
