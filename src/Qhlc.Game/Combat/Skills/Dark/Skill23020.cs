namespace Qhlc.Game;

/// <summary>真‧毒飛輪（23020）：敌方单体，造成伤害并施加中毒。</summary>
/// <remarks>
/// 起阵第十三帧发出双层飞轮，抵达后分裂，再于目标位置同步展开三层毒光。
/// 对照 TFlywheel。声音调用：WB0011.WAV。
/// </remarks>
internal sealed class Skill23020(SkillContext cast) : StripPlayback(cast);
