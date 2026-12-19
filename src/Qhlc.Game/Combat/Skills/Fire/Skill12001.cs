namespace Qhlc.Game;

/// <summary>縱火術（12001）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 法阵结束后发射随阵营切换朝向的火焰弹，落点燃起火焰。
/// 原表现类：TAblaze。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill12001(SkillContext cast) : AblazePlayback(cast);
