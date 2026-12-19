namespace Qhlc.Game;

/// <summary>式鬼吸魂（13030）：敌方最多 3 人，造成伤害，按实际扣除的生命值为施法者回血。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10077，在目标处播放L10417、L10406、L10369图层。
/// 原表现类：THealthDrawer。音效：WA0051.WAV。
/// </remarks>
internal sealed class Skill13030(SkillContext cast) : StripPlayback(cast);
