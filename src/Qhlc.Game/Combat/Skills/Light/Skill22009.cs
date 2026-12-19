namespace Qhlc.Game;

/// <summary>光速投擲（22009）：敌方最多 5 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10840、L10841、L10842等图层。
/// 原表现类：TLightThrow。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill22009(SkillContext cast) : StripPlayback(cast);
