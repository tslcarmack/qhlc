namespace Qhlc.Game;

/// <summary>震電（13033）：敌方最多 4 人，造成伤害。</summary>
/// <remarks>
/// 施法者靠近目标后出击，在目标处播放L10430、L10431、L10328等图层。
/// 原表现类：TQuakeLightning。音效：WB0002.WAV。
/// </remarks>
internal sealed class Skill13033(SkillContext cast) : StripPlayback(cast);
