namespace Qhlc.Game;

/// <summary>雷火召臨（12030）：敌方最多 6 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10078，在目标处播放L10362、L10412、L10050等图层。
/// 原表现类：TThunderFire。音效：WA0087.wav。
/// </remarks>
internal sealed class Skill12030(SkillContext cast) : StripPlayback(cast);
