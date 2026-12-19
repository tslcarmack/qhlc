namespace Qhlc.Game;

/// <summary>闇黑連斬（23016）：敌方单体，连续结算两次伤害。</summary>
/// <remarks>
/// 施法者靠近目标后出击，在目标处播放L10932、L10933、L10934等图层。图层时序为估算值。
/// 原表现类：TDarknessBehead。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill23016(SkillContext cast) : StripPlayback(cast);
