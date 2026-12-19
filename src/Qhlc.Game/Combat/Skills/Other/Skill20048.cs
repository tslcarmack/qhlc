namespace Qhlc.Game;

/// <summary>超級旋風（20048）：敌方最多 3 人，用旋风卷起目标，限制其行动。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10077，L10017沿直线飞向落点。
/// 原表现类：TWhirlWind3。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20048(SkillContext cast) : StripPlayback(cast);
