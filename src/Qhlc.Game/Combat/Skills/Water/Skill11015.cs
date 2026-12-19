namespace Qhlc.Game;

/// <summary>融冰（11015）：友方单体，解除冰封。</summary>
/// <remarks>
/// 起手 1 秒后在目标身上同时播放融冰与碎冰效果。
/// 原表现类：TDisIce。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill11015(SkillContext cast) : TimedTargetPlayback(cast, 1000, sealX: 7);
