namespace Qhlc.Game;

/// <summary>光之鏡（22006）：友方最多 3 人，为目标施加护盾。</summary>
/// <remarks>
/// 护盾先直落再切换抛物线，落地定在第十二帧并同步展开脚下两层光效。
/// 对照 TLightShield。本地反馈声：WB0016.WAV。
/// </remarks>
internal sealed class Skill22006(SkillContext cast) : DescendingShieldPlayback(cast);
