namespace Qhlc.Game;

/// <summary>天火鎌斬（21014）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，L10440沿弧线飞向落点，在目标处播放L10585、L10584、L10408等图层。
/// 原表现类：TFireSickle。音效：WB0005.WAV。
/// </remarks>
internal sealed class Skill21014(SkillContext cast) : StripPlayback(cast);
