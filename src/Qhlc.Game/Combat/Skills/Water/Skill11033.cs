namespace Qhlc.Game;

/// <summary>斬騎凜一閃（11033）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 骑将与三道残影按方向列阵，二百毫秒后起尘，再等六百毫秒突进，接触后穿过目标。
/// 对照 TKnightStrike。声音调用：WB0015.WAV、WB0003.WAV。
/// </remarks>
internal sealed class Skill11033(SkillContext cast) : KnightThrustPlayback(cast);
