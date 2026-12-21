namespace Qhlc.Game;

/// <summary>井闌/箭塔（20013）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 按阵营选取箭矢第三帧，连续发射三轮，各轮到达时播放独立声音。
/// 对照 TArrowTower。声音调用：WB0011.WAV。
/// </remarks>
internal sealed class Skill20013(SkillContext cast) : TowerVolleyPlayback(cast);
