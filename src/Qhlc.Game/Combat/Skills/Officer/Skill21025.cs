namespace Qhlc.Game;

/// <summary>狂蛇奪首（21025）：敌方最多 2 人，造成伤害。</summary>
/// <remarks>
/// 施法者靠近目标后出击，L10767沿直线飞向落点，在目标处播放L10092、L10697、L10020等图层。
/// 原表现类：TSnakeEight。音效：WA0069.wav。
/// </remarks>
internal sealed class Skill21025(SkillContext cast) : StripPlayback(cast);
