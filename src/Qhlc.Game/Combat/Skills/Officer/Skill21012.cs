namespace Qhlc.Game;

/// <summary>回馬流星槍（21012）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者靠近目标后出击，L10567沿直线飞向落点，在目标处播放L10564、L10559、L10561等图层。
/// 原表现类：TBackThrust。音效：WB0003.WAV。
/// </remarks>
internal sealed class Skill21012(SkillContext cast) : StripPlayback(cast);
