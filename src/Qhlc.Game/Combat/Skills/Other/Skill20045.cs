namespace Qhlc.Game;

/// <summary>神怒天誅（20045）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10019图层。
/// 原表现类：TWrath。音效：WB0020.WAV。
/// </remarks>
internal sealed class Skill20045(SkillContext cast) : StripPlayback(cast);
