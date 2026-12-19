namespace Qhlc.Game;

/// <summary>霜寒凍裂（11023）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10070，L10288沿直线飞向落点，在目标处播放L10286图层。
/// 原表现类：TSnowWintwer。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill11023(SkillContext cast) : StripPlayback(cast);
