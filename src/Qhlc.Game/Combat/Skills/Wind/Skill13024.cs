namespace Qhlc.Game;

/// <summary>幻影連擊（13024）：敌方单体，连续结算两次伤害。</summary>
/// <remarks>
/// 施法者在目标两侧穿梭后从上方落击，三组剑光每隔 500 毫秒出现一次。
/// 原表现类：TShaowRepeated。音效：WB0015.WAV、WB0002.WAV。
/// </remarks>
internal sealed class Skill13024(SkillContext cast) : ShadowComboPlayback(cast);
