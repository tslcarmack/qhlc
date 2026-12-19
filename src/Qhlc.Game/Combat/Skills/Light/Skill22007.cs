namespace Qhlc.Game;

/// <summary>光泉灌注（22007）：友方单体，同时恢复生命值和 SP。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10819，在目标处播放L10821、L10822、L10823图层。
/// 原表现类：TLightHealth。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill22007(SkillContext cast) : LightHealthPlayback(cast);
