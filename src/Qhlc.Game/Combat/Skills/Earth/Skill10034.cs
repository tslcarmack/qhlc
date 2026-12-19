namespace Qhlc.Game;

/// <summary>黑屠岩王殺（10034）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10080，在目标处播放L10171、L10503、L10504等图层。
/// 原表现类：TGiantSnake。音效：WA0066.wav。
/// </remarks>
internal sealed class Skill10034(SkillContext cast) : StripPlayback(cast);
