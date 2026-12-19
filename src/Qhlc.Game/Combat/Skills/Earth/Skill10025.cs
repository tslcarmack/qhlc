namespace Qhlc.Game;

/// <summary>土崩陣（10025）：敌方最多 3 人，使目标迟缓。</summary>
/// <remarks>
/// 起手 800 毫秒后，各目标脚下同时出现震动和扬尘。
/// 原表现类：TLandslip。音效：WB0020.WAV。
/// </remarks>
internal sealed class Skill10025(SkillContext cast) : TimedTargetPlayback(cast, 800, 800);
