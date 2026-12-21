namespace Qhlc.Game;

/// <summary>無形無相（13025）：友方单体，使目标隐身并躲避攻击。</summary>
/// <remarks>
/// 风阵后在受益者身上保留两秒二的隐身层。
/// 对照 TInvisible。本地反馈声：WB0016.WAV。
/// </remarks>
internal sealed class Skill13025(SkillContext cast) : TimedTargetPlayback(cast, 800, 2200, sealX: 5);
