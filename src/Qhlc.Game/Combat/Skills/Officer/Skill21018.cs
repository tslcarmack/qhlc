namespace Qhlc.Game;

/// <summary>炎刃斬（21018）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者靠近目标后出击，在目标处播放L10678、L10679、L10588等图层。
/// 原表现类：TKurningSword。音效：WB0023.wav。
/// </remarks>
internal sealed class Skill21018(SkillContext cast) : StripPlayback(cast);
