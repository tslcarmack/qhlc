namespace Qhlc.Game;

/// <summary>震地槌（21001）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者靠近目标后出击，在自身位置播放 L10080，在目标处播放L10378、L10382、L10379等图层。
/// 原表现类：TShakeMallet。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill21001(SkillContext cast) : StripPlayback(cast);
