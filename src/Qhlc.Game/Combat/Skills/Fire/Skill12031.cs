namespace Qhlc.Game;

/// <summary>陽炎（12031）：敌方最多 2 人，造成伤害。</summary>
/// <remarks>
/// 施法者靠近目标后出击，在目标处播放L10167、L10050、L10161等图层。
/// 原表现类：TSeaOfFire。音效：WB0021.wav。
/// </remarks>
internal sealed class Skill12031(SkillContext cast) : StripPlayback(cast);
