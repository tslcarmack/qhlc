namespace Qhlc.Game;

/// <summary>城門（16002）：友方最多 10 人，为目标施加护盾。</summary>
/// <remarks>
/// 按阵营选取箭矢第三帧，连续发射三轮，各轮到达时播放独立声音。
/// 对照 TCityWall。声音调用：WB0011.WAV。
/// </remarks>
internal sealed class Skill16002(SkillContext cast) : TowerVolleyPlayback(cast);
