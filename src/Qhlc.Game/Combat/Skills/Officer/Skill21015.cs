namespace Qhlc.Game;

/// <summary>洸閃二段式（21015）：敌方单体，连续结算两次伤害。</summary>
/// <remarks>
/// 施法者靠近目标后出击，在自身位置播放 L10662，L10662沿直线飞向落点，在目标处播放L10642、L10643、L10409等图层。
/// 原表现类：TBravelyTwoGradation。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill21015(SkillContext cast) : StripPlayback(cast);
