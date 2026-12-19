namespace Qhlc.Game;

/// <summary>大喝（14006）：敌方最多 2 人，使目标眩晕，暂时无法行动。</summary>
/// <remarks>
/// 蓄力后按阵营朝向展开声波，再以末帧向各目标飞去。
/// 原表现类：TLoudShout。音效：WA0064.wav、WB0011.wav。
/// </remarks>
internal sealed class Skill14006(SkillContext cast) : LoudShoutPlayback(cast);
