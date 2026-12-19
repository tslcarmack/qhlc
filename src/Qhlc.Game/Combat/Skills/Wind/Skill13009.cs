namespace Qhlc.Game;

/// <summary>風捲殘雲（13009）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者靠近目标后出击，L10017沿直线飞向落点，在目标处播放L10016、L10010图层。
/// 原表现类：TPlantGarlic。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill13009(SkillContext cast) : StripPlayback(cast);
