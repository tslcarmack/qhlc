namespace Qhlc.Game;

/// <summary>狂炎斬（12012）：敌方最多 6 人，造成伤害。</summary>
/// <remarks>
/// 按阵营选择斩击方向，连续发出六道剑光，穿过目标后逐次爆开。
/// 原表现类：TRabid。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill12012(SkillContext cast) : RabidPlayback(cast);
