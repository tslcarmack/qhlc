namespace Qhlc.Game;

/// <summary>山嵐（13029）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者靠近目标后出击，L10419沿直线飞向落点，在目标处播放L10342、L10171、L10435图层。
/// 原表现类：TMountainThrow。音效：WB0021.wav。
/// </remarks>
internal sealed class Skill13029(SkillContext cast) : StripPlayback(cast);
