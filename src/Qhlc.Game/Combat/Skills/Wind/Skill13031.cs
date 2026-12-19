namespace Qhlc.Game;

/// <summary>風擎雷鳴（13031）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，L10525沿直线飞向落点，在目标处播放L10524图层。
/// 原表现类：TFlashingStiffWind。音效：WA0087.wav。
/// </remarks>
internal sealed class Skill13031(SkillContext cast) : StripPlayback(cast);
