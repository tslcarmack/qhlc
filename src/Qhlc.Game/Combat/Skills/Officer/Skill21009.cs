namespace Qhlc.Game;

/// <summary>殞星落（21009）：敌方最多 5 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10080图层。
/// 原表现类：TMeteor。音效：WB0020.WAV。
/// </remarks>
internal sealed class Skill21009(SkillContext cast) : StripPlayback(cast);
