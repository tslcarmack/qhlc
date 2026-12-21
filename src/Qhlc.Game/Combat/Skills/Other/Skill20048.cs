namespace Qhlc.Game;

/// <summary>超級旋風（20048）：敌方最多 3 人，用旋风卷起目标，限制其行动。</summary>
/// <remarks>
/// 风阵后旋风按距离飞到各目标，后续旋转由状态层接管。
/// 对照 TWhirlWind3。声音调用：WB0011.WAV。
/// </remarks>
internal sealed class Skill20048(SkillContext cast) : WhirlWindPlayback(cast);
