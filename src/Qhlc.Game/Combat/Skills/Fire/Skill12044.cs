namespace Qhlc.Game;

/// <summary>白虎藏地噬奧義（12044）：敌方最多 5 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10979、L10980、L10981图层。
/// 原表现类：TSkill_12043。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill12044(SkillContext cast) : StripPlayback(cast);
