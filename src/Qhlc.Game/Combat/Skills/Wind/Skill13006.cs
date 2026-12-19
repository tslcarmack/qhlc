namespace Qhlc.Game;

/// <summary>暴風（13006）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 风柱从目标脚下向上升起 100 像素，升起后 10 毫秒触发命中。
/// 原表现类：TGale。音效：WA0059.WAV、WB0011.wav。
/// </remarks>
internal sealed class Skill13006(SkillContext cast) : GalePlayback(cast);
