namespace Qhlc.Game;

/// <summary>霜雷拳（11028）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者靠近目标后出击，在目标处播放L10415、L10289、L10402等图层。图层时序为估算值。
/// 原表现类：TFreezePunch。音效：WA0060.WAV。
/// </remarks>
internal sealed class Skill11028(SkillContext cast) : StripPlayback(cast);
