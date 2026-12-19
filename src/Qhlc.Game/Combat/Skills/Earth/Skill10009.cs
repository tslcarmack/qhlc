namespace Qhlc.Game;

/// <summary>解結界（10009）：敌方单体，解除目标的护盾。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10080，在目标处播放L10127、L10045图层。
/// 原表现类：TDisBoundary。解除效果借用 WB0016.WAV，不触发攻击音。
/// </remarks>
internal sealed class Skill10009(SkillContext cast) : TimedTargetPlayback(cast, 800, sealX: 6);
