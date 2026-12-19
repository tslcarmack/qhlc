namespace Qhlc.Game;

/// <summary>福神（20005）：友方单体，为目标施加强化状态。</summary>
/// <remarks>
/// 施法者前移至施法位，L10155沿直线飞向落点，在目标处播放L10082图层。
/// 原表现类：TGod。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20005(SkillContext cast) : StripPlayback(cast);
