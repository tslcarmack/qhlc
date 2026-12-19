namespace Qhlc.Game;

/// <summary>地牙（10006）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 从原位跳到目标身前，落地时三道地裂和两层地牙同时出现，200 毫秒后跳回。
/// 原表现类：TGrassTree。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill10006(SkillContext cast) : GrassTreePlayback(cast);
