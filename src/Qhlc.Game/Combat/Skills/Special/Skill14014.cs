namespace Qhlc.Game;

/// <summary>解毒（14014）：友方单体，解除中毒。</summary>
/// <remarks>
/// 施法 800 毫秒后，八个光点从目标处沿不同弧线散开。
/// 原表现类：TDisPoision。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill14014(SkillContext cast) : DisPoisonPlayback(cast);
