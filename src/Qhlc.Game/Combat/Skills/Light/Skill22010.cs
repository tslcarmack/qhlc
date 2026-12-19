namespace Qhlc.Game;

/// <summary>金幣攻擊（22010）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10905、L10906、L10907图层。
/// 原表现类：TGoldAttack。音效：WA0072.wav。
/// </remarks>
internal sealed class Skill22010(SkillContext cast) : StripPlayback(cast);
