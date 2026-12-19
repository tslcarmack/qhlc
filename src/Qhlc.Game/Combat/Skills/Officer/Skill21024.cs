namespace Qhlc.Game;

/// <summary>托刀法奧義。冷月青虹（21024）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 按朝向展开刀光，在第 2、4、6 帧连续出现命中火花，第 7 帧结算。
/// 原表现类：TColdGorgeous。音效：WB0005.WAV。
/// </remarks>
internal sealed class Skill21024(SkillContext cast) : ColdGorgeousPlayback(cast);
