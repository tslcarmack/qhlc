namespace Qhlc.Game;

/// <summary>黑旋斬（23003）：敌方最多 3 人，造成伤害。</summary>
/// <remarks>
/// 施法者靠近目标后出击，在目标处播放L10815、L10816图层。
/// 原表现类：TBlackRotaryCut。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill23003(SkillContext cast) : StripPlayback(cast);
