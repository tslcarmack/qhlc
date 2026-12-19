namespace Qhlc.Game;

/// <summary>風火輪（12008）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 三个火轮在施法者周围点燃，每隔 100 毫秒发射一个，抵达目标后分别爆开。
/// 原表现类：TFireWheel。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill12008(SkillContext cast) : StripPlayback(cast);
