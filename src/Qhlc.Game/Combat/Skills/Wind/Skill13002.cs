namespace Qhlc.Game;

/// <summary>旋風（13002）：敌方单体，用旋风卷起目标，限制其行动。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10077，L10017沿直线飞向落点。
/// 原表现类：TWhirlWind。音效：WA0059.WAV。
/// </remarks>
internal sealed class Skill13002(SkillContext cast) : WhirlWindPlayback(cast);
