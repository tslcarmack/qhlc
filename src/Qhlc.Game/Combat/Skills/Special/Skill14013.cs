namespace Qhlc.Game;

/// <summary>鼓舞（14013）：友方单体，为目标施加强化状态。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10079，L10123沿直线飞向落点，在目标处播放L10122、L10144、L10022图层。
/// 原表现类：TInspire。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill14013(SkillContext cast) : StripPlayback(cast);
