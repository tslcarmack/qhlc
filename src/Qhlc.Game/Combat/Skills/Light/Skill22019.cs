namespace Qhlc.Game;

/// <summary>真‧眩光（22019）：敌方最多 3 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10835、L10836、L10837等图层。
/// 原表现类：TGlare。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill22019(SkillContext cast) : StripPlayback(cast);
