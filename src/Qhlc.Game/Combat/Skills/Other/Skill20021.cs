namespace Qhlc.Game;

/// <summary>龜掌亂拍（20021）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10016、L10010、L10085等图层。
/// 原表现类：TTurtleRHand。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20021(SkillContext cast) : StripPlayback(cast);
