namespace Qhlc.Game;

/// <summary>解鏡（10014）：敌方单体，解除镜和灵镜的反射效果。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10080，在目标处播放L10131、L10045图层。
/// 原表现类：TDisMirror。解除效果借用 WB0016.WAV，不触发攻击音。
/// </remarks>
internal sealed class Skill10014(SkillContext cast) : TimedTargetPlayback(cast, 800, sealX: 6);
