namespace Qhlc.Game;

/// <summary>戰象衝鋒（10032）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10080图层。
/// 原表现类：TWarElephant。音效：WA0089.wav。
/// </remarks>
internal sealed class Skill10032(SkillContext cast) : StripPlayback(cast);
