namespace Qhlc.Game;

/// <summary>流星鐵砲（10029）：敌方最多 3 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10080，L10449沿弧线飞向落点，在目标处播放L10451、L10452图层。
/// 原表现类：TShootingStarShell。音效：WA0066.wav。
/// </remarks>
internal sealed class Skill10029(SkillContext cast) : StripPlayback(cast);
