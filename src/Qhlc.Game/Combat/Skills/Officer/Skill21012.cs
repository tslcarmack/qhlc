namespace Qhlc.Game;

/// <summary>回馬流星槍（21012）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 骑将与三道残影按方向列阵，二百毫秒后起尘，再等六百毫秒突进，接触后穿过目标。
/// 对照 TBackThrust。声音调用：WB0015.WAV、WB0003.WAV。
/// </remarks>
internal sealed class Skill21012(SkillContext cast) : KnightThrustPlayback(cast);
