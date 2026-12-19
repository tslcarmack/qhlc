namespace Qhlc.Game;

/// <summary>爆破（20044）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，L10708沿弧线飞向落点，在目标处播放L10104、L10289图层。
/// 原表现类：TExplode。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20044(SkillContext cast) : StripPlayback(cast);
