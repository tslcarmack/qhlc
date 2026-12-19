namespace Qhlc.Game;

/// <summary>亂擊（13013）：敌方最多 4 人，造成伤害。</summary>
/// <remarks>
/// 施法者靠近目标后出击，在目标处播放L10000、L10040图层。
/// 原表现类：TRandomHit。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill13013(SkillContext cast) : StripPlayback(cast);
