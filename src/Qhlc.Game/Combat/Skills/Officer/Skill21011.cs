namespace Qhlc.Game;

/// <summary>火鳳殞天（21011）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10078，L10167沿直线飞向落点，在目标处播放L10055、L10274图层。
/// 原表现类：TPhoenixRabid。音效：WA0067.wav、WA0081.wav。
/// </remarks>
internal sealed class Skill21011(SkillContext cast) : StripPlayback(cast);
