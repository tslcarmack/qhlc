namespace Qhlc.Game;

/// <summary>狼星砲（10030）：敌方最多 6 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，L10447沿直线飞向落点，在目标处播放L10016、L10010图层。
/// 原表现类：TToothedBall。音效：WA0066.wav。
/// </remarks>
internal sealed class Skill10030(SkillContext cast) : StripPlayback(cast);
