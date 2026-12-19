namespace Qhlc.Game;

/// <summary>妙手回春（11026）：友方单体，同时恢复生命值和 SP。</summary>
/// <remarks>
/// 施法者同时亮起两层光效，800 毫秒后目标出现治疗光，随后叠加两层恢复效果。
/// 原表现类：TBodyMindHealth。音效：WA0070.wav。
/// </remarks>
internal sealed class Skill11026(SkillContext cast) : BodyMindHealthPlayback(cast);
