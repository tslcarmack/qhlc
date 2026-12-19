namespace Qhlc.Game;

/// <summary>連擊（13010）：敌方单体，连续结算两次伤害。</summary>
/// <remarks>
/// 施法者靠近目标后出击，在目标处播放L10000、L10040图层。
/// 原表现类：TDoubleHit。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill13010(SkillContext cast) : StripPlayback(cast);
