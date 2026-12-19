namespace Qhlc.Game;

/// <summary>三人旋風（20027）：敌方最多 3 人，用旋风卷起目标，限制其行动。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10077，L10017沿直线飞向落点。
/// 原表现类：TWhirlWind3。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20027(SkillContext cast) : StripPlayback(cast);
