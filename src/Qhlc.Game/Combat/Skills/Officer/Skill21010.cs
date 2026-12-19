namespace Qhlc.Game;

/// <summary>小霸王重拳（21010）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者靠近目标后出击，在自身位置播放 L10550，在目标处播放L10000、L10040图层。
/// 原表现类：TBoxingOfSun。音效：WB0009.WAV。
/// </remarks>
internal sealed class Skill21010(SkillContext cast) : StripPlayback(cast);
