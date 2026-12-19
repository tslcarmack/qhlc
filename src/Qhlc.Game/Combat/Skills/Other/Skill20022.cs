namespace Qhlc.Game;

/// <summary>龜速（20022）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10016图层。
/// 原表现类：TTurtleLHand。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20022(SkillContext cast) : StripPlayback(cast);
