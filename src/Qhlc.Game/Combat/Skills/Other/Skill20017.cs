namespace Qhlc.Game;

/// <summary>右龍爪（20017）：敌方最多 6 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，L10017沿直线飞向落点，在目标处播放L10016图层。
/// 原表现类：TSweepClaw。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20017(SkillContext cast) : StripPlayback(cast);
