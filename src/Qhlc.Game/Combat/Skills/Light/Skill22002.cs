namespace Qhlc.Game;

/// <summary>佛光掌（22002）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者靠近目标后出击，在目标处播放L10830、L10831、L10832等图层。图层时序为估算值。
/// 原表现类：TLightHand。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill22002(SkillContext cast) : StripPlayback(cast);
