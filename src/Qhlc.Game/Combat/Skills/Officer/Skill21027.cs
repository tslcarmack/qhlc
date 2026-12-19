namespace Qhlc.Game;

/// <summary>桃園結義（21027）：友方最多 10 人，为目标施加强化状态。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10710、L10711、L10778等图层。
/// 原表现类：TPeachJust。音效：WB0017.wav。
/// </remarks>
internal sealed class Skill21027(SkillContext cast) : StripPlayback(cast);
