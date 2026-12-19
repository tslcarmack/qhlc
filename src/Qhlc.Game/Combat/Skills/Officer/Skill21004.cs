namespace Qhlc.Game;

/// <summary>破空閃（21004）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者靠近目标后出击，在目标处播放L10283、L10342、L10349图层。
/// 原表现类：TRuptureSky。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill21004(SkillContext cast) : StripPlayback(cast);
